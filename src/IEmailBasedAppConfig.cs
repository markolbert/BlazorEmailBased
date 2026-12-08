namespace J4JSoftware.BlazorEmailBased.Services;

public interface IEmailBasedAppConfig
{
    string SiteTitle { get; }
    string Copyright { get; } 

    // Runs once at startup (or on demand) using scoped services like UserManager
    Task<List<int>> GetUserIdsAsync(CancellationToken cancellationToken = default);
}
