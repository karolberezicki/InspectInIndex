using EPiServer.Shell.Security;
using Microsoft.Extensions.Options;

namespace InspectInIndex.Sample.Business.Users;

/// <summary>
/// Passwords for the sample's users, kept in user secrets under SampleUsers. A user whose
/// password isn't set isn't created.
/// </summary>
public class SampleUserOptions
{
    public string AdminPassword { get; set; }

    public string EditorPassword { get; set; }
}

/// <summary>
/// Creates the sample's users when the site starts in Development:
/// <list type="bullet">
/// <item><c>admin</c>, in WebAdmins: full access to all content.</item>
/// <item><c>editor</c>, in WebEditors: can use the edit UI and open the Inspect in index view, but
/// the content's access rights give WebEditors nothing, so it has only Everyone's Read.</item>
/// </list>
/// It runs before the site takes requests, so on a new database the first request isn't sent to
/// /Util/Register. A user that exists keeps its password; only a missing role is added.
/// </summary>
public class SampleUserSeeder : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SampleUserOptions _options;
    private readonly ILogger<SampleUserSeeder> _logger;

    public SampleUserSeeder(IServiceScopeFactory scopeFactory, IOptions<SampleUserOptions> options, ILogger<SampleUserSeeder> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            // The providers are transient but work on the scoped Identity DbContext.
            await using var scope = _scopeFactory.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UIUserProvider>();
            var roles = scope.ServiceProvider.GetRequiredService<UIRoleProvider>();

            await EnsureUserAsync(users, roles, "admin", "WebAdmins", nameof(SampleUserOptions.AdminPassword), _options.AdminPassword);
            await EnsureUserAsync(users, roles, "editor", "WebEditors", nameof(SampleUserOptions.EditorPassword), _options.EditorPassword);
        }
        catch (Exception ex)
        {
            // Not fatal: without users the site falls back to /Util/Register.
            _logger.LogError(ex, "Could not create the sample users.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureUserAsync(UIUserProvider users, UIRoleProvider roles,
        string userName, string role, string passwordKey, string password)
    {
        if (await users.GetUserAsync(userName) == null)
        {
            if (string.IsNullOrEmpty(password))
            {
                _logger.LogWarning("SampleUsers:{PasswordKey} isn't set in user secrets, so the user '{UserName}' isn't created.",
                    passwordKey, userName);
                return;
            }

            var result = await users.CreateUserAsync(userName, password, $"{userName}@example.com", null, null, isApproved: true);
            if (result.Status != UIUserCreateStatus.Success)
            {
                _logger.LogError("Could not create the user '{UserName}' ({Status}): {Errors}",
                    userName, result.Status, string.Join(" ", result.Errors ?? []));
                return;
            }
            _logger.LogInformation("Created the user '{UserName}'.", userName);
        }

        if (!await roles.RoleExistsAsync(role))
        {
            await roles.CreateRoleAsync(role);
        }

        await foreach (var existing in roles.GetRolesForUserAsync(userName))
        {
            if (string.Equals(existing, role, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
        await roles.AddUserToRolesAsync(userName, [role]);
        _logger.LogInformation("Added the user '{UserName}' to {Role}.", userName, role);
    }
}

public static class SampleUserServiceCollectionExtensions
{
    /// <summary>
    /// Call after AddCms (or AddCommerce): hosted services start in the order they're added, and the
    /// CMS creates the user tables while it initializes.
    /// </summary>
    public static IServiceCollection AddSampleUsers(this IServiceCollection services)
    {
        services.AddOptions<SampleUserOptions>().BindConfiguration("SampleUsers");
        services.AddHostedService<SampleUserSeeder>();
        return services;
    }
}
