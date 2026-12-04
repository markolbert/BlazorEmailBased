namespace J4JSoftware.BlazorEmailBased;

public record EmailBasedDevelopmentSettings
{
    public bool EnableEfCoreLogging { get; init; }
    
    public bool RestrictNonAdmins { get; init; }

    public bool RouteLoginsToAdminEmail { get; set; } = false;

    public bool ForceLoginEmail { get; set; } = false;
}
