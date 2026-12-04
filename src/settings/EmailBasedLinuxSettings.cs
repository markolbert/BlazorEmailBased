namespace J4JSoftware.BlazorEmailBased;

public record EmailBasedLinuxSettings
{
    public string KeyPath { get; init; } = string.Empty;
    public string AppName { get; init; } = string.Empty;
}
