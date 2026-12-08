using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorEmailBased.Services;

public static class WebApplicationExtensions
{
    public static async Task InitializeBlazorEmailBasedAsync(
        this WebApplication app,
        CancellationToken cancellationToken = default
    )
    {
        await using var scope = app.Services.CreateAsyncScope();

        var config = scope.ServiceProvider.GetRequiredService<IEmailBasedAppConfig>();
        var oklchServices = scope.ServiceProvider.GetRequiredService<OklchServices>();

        var userIds = await config.GetUserIdsAsync( cancellationToken );

        oklchServices.GenerateIdComplements( userIds );
    }
}
