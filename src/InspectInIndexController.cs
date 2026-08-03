using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using EPiServer;
using EPiServer.Core;
using EPiServer.Find;
using EPiServer.Find.Api;
using EPiServer.Find.Cms;
using EPiServer.Shell.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;

namespace EPiCode.InspectInIndex
{
    [ApiController]
    [Route("EPiServer/" + Constants.ModuleName + "/InspectInIndex")]
    [Authorize(Policy = Constants.PolicyName)]
    [Authorize(Policy = ShellModule.ReadOnlyShellModulePolicy)]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class InspectInIndexController : ControllerBase
    {
        private const int VerificationAttempts = 3;
        private static readonly TimeSpan VerificationDelay = TimeSpan.FromMilliseconds(250);

        // Responses are serialized explicitly so the wire format is independent of how
        // the host site has configured its MVC formatters (System.Text.Json vs Newtonsoft).
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IContentLoader _contentLoader;
        private readonly IContentIndexer _contentIndexer;
        private readonly IClient _client;
        private readonly LanguageRoutingFactory _languageRoutingFactory;

        public InspectInIndexController(
            IContentLoader contentLoader,
            IContentIndexer contentIndexer,
            IClient client,
            LanguageRoutingFactory languageRoutingFactory)
        {
            _contentLoader = contentLoader;
            _contentIndexer = contentIndexer;
            _client = client;
            _languageRoutingFactory = languageRoutingFactory;
        }

        [HttpGet("document")]
        public IActionResult GetDocument(string id, string language = null)
        {
            if (!TryLoadContent(id, language, out var content, out var errorResult))
            {
                return errorResult;
            }

            try
            {
                var lookup = FetchDocument(content);
                if (lookup.Found)
                {
                    return JsonResponse(StatusCodes.Status200OK, new
                    {
                        indexed = true,
                        indexId = lookup.IndexId,
                        typeName = lookup.TypeName,
                        version = lookup.Result.Version,
                        document = ToJsonElement(lookup.Result.Source)
                    });
                }

                return JsonResponse(StatusCodes.Status200OK, new
                {
                    indexed = false,
                    indexId = lookup.IndexId,
                    typeName = lookup.TypeName
                });
            }
            catch (Exception ex) when (IsFindFailure(ex))
            {
                return FindFailure(ex);
            }
        }

        [HttpPost("reindex")]
        public async Task<IActionResult> Reindex([FromBody] IndexRequest request)
        {
            if (!TryLoadContent(request?.Id, request?.Language, out var content, out var errorResult))
            {
                return errorResult;
            }

            try
            {
                var results = _contentIndexer.Index(content).ToList();
                var summaries = results
                    .Select(r => new
                    {
                        ok = r.Ok,
                        indexId = r.IndexId,
                        language = r.Language,
                        excludedByConventions = r.ExcludedByConventions,
                        error = r.Error
                    })
                    .ToList();

                if (results.Count == 0 || results.All(r => r.ExcludedByConventions))
                {
                    return JsonResponse(StatusCodes.Status200OK, new
                    {
                        indexed = false,
                        excludedByConventions = true,
                        results = summaries
                    });
                }

                var failure = results.FirstOrDefault(r => !r.Ok && !r.ExcludedByConventions);
                if (failure != null)
                {
                    return JsonResponse(StatusCodes.Status502BadGateway, new
                    {
                        error = "indexingFailed",
                        message = string.IsNullOrEmpty(failure.Error)
                            ? "Find reported the indexing as failed."
                            : failure.Error,
                        results = summaries
                    });
                }

                var lookup = await VerifyAsync(content, expectPresent: true);
                if (lookup.Found)
                {
                    return JsonResponse(StatusCodes.Status200OK, new
                    {
                        indexed = true,
                        verified = true,
                        indexId = lookup.IndexId,
                        typeName = lookup.TypeName,
                        version = lookup.Result.Version,
                        document = ToJsonElement(lookup.Result.Source),
                        results = summaries
                    });
                }

                return JsonResponse(StatusCodes.Status502BadGateway, new
                {
                    error = "verificationFailed",
                    message = "The content was submitted for indexing but the document could not be read back from the index.",
                    results = summaries
                });
            }
            catch (Exception ex) when (IsFindFailure(ex))
            {
                return FindFailure(ex);
            }
        }

        [HttpDelete("document")]
        public async Task<IActionResult> Delete(string id, string language = null)
        {
            if (!TryLoadContent(id, language, out var content, out var errorResult))
            {
                return errorResult;
            }

            try
            {
                var results = _contentIndexer.Delete(content).ToList();
                var summaries = results
                    .Select(r => new { ok = r.Ok, indexId = r.Id, found = r.Found })
                    .ToList();

                // The delete result alone is not proof (a missing document can report !Ok);
                // reading the document back is what tells us whether the index reflects the delete.
                var lookup = await VerifyAsync(content, expectPresent: false);
                if (!lookup.Found)
                {
                    return JsonResponse(StatusCodes.Status200OK, new
                    {
                        deleted = true,
                        verified = true,
                        results = summaries
                    });
                }

                var failure = results.FirstOrDefault(r => !r.Ok);
                return JsonResponse(StatusCodes.Status502BadGateway, new
                {
                    error = failure != null ? "deleteFailed" : "verificationFailed",
                    message = failure != null
                        ? $"Find reported the delete of '{failure.Id}' as not ok."
                        : "The document is still present in the index after the delete request.",
                    results = summaries
                });
            }
            catch (Exception ex) when (IsFindFailure(ex))
            {
                return FindFailure(ex);
            }
        }

        private bool TryLoadContent(string id, string language, out IContent content, out IActionResult errorResult)
        {
            content = null;
            errorResult = null;

            if (string.IsNullOrWhiteSpace(id) || !ContentReference.TryParse(id, out var reference) || ContentReference.IsNullOrEmpty(reference))
            {
                errorResult = JsonResponse(StatusCodes.Status400BadRequest, new
                {
                    error = "invalidId",
                    message = $"'{id}' is not a valid content reference."
                });
                return false;
            }

            CultureInfo culture = null;
            if (!string.IsNullOrWhiteSpace(language))
            {
                try
                {
                    culture = CultureInfo.GetCultureInfo(language);
                }
                catch (CultureNotFoundException)
                {
                    errorResult = JsonResponse(StatusCodes.Status400BadRequest, new
                    {
                        error = "invalidLanguage",
                        message = $"'{language}' is not a valid language."
                    });
                    return false;
                }
            }

            var found = culture != null
                ? _contentLoader.TryGet(reference, culture, out content)
                : _contentLoader.TryGet(reference, out content);

            if (!found || content == null)
            {
                errorResult = JsonResponse(StatusCodes.Status404NotFound, new
                {
                    error = "contentNotFound",
                    message = culture != null
                        ? $"No content found for reference '{id}' in language '{culture.Name}'."
                        : $"No content found for reference '{id}'."
                });
                return false;
            }

            return true;
        }

        private DocumentLookup FetchDocument(IContent content)
        {
            var typeName = _client.Conventions.TypeNameConvention.GetTypeName(content.GetOriginalType());
            var indexId = content.GetIndexId();
            var command = _client.NewCommand(context => new GetCommand<JObject>(context, _client.DefaultIndex, typeName, indexId));

            if (content is ILocale locale)
            {
                var languageRouting = _languageRoutingFactory.CreateLanguageRouting(locale);
                if (languageRouting != null)
                {
                    command.LanguageRouting = languageRouting;
                }
            }

            return new DocumentLookup(typeName, indexId, command.Execute());
        }

        private async Task<DocumentLookup> VerifyAsync(IContent content, bool expectPresent)
        {
            var lookup = FetchDocument(content);

            for (var attempt = 1; attempt < VerificationAttempts && lookup.Found != expectPresent; attempt++)
            {
                await Task.Delay(VerificationDelay);
                lookup = FetchDocument(content);
            }

            return lookup;
        }

        private static JsonElement ToJsonElement(JObject document)
        {
            return JsonSerializer.Deserialize<JsonElement>(document.ToString(Newtonsoft.Json.Formatting.None));
        }

        private static bool IsFindFailure(Exception ex)
        {
            return ex is ServiceException or ClientException or HttpRequestException or AggregateException;
        }

        private static IActionResult FindFailure(Exception ex)
        {
            var message = ex is AggregateException aggregate
                ? aggregate.Flatten().InnerExceptions.Select(inner => inner.Message).FirstOrDefault() ?? aggregate.Message
                : ex.Message;

            return JsonResponse(StatusCodes.Status502BadGateway, new
            {
                error = "findRequestFailed",
                message
            });
        }

        private static ContentResult JsonResponse(int statusCode, object value)
        {
            return new ContentResult
            {
                StatusCode = statusCode,
                Content = JsonSerializer.Serialize(value, SerializerOptions),
                ContentType = "application/json"
            };
        }

        private sealed record DocumentLookup(string TypeName, string IndexId, GetResult<JObject> Result)
        {
            public bool Found => Result.Source != null;
        }
    }

    public class IndexRequest
    {
        public string Id { get; set; }

        public string Language { get; set; }
    }
}
