using EPiServer.Web;

namespace InspectInIndex.Sample.Business.Catalog;

/// <summary>
/// Runs <see cref="SampleCatalogSeeder"/> on the first request after the site starts, once the CMS
/// and Commerce are fully initialized. It is registered after AddCms, so on a new database it runs
/// after the Alloy content has been imported.
/// </summary>
public class SampleCatalogInitializer : IBlockingFirstRequestInitializer
{
    // Run in order, after the default site content import that AddCms registers.
    public bool CanRunInParallel => false;

    public Task InitializeAsync(HttpContext httpContext)
    {
        var services = httpContext.RequestServices;
        try
        {
            services.GetRequiredService<SampleCatalogSeeder>().Seed();
        }
        catch (Exception ex)
        {
            // The site stays usable without the sample catalog; the log says what went wrong.
            services.GetRequiredService<ILogger<SampleCatalogInitializer>>()
                .LogError(ex, "Could not create the sample catalog.");
        }

        return Task.CompletedTask;
    }
}

public static class SampleCatalogServiceCollectionExtensions
{
    /// <summary>
    /// Creates the sample catalog on the first request. Call after AddCms or AddCommerce.
    /// </summary>
    public static IServiceCollection AddSampleCatalog(this IServiceCollection services)
    {
        services.AddTransient<SampleCatalogSeeder>();
        services.AddSingleton<IFirstRequestInitializer, SampleCatalogInitializer>();
        return services;
    }
}
