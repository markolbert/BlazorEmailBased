using J4JSoftware.BlazorSupport.Services;


using Microsoft.AspNetCore.Identity;

namespace J4JSoftware.BlazorEmailBased.Services;

public class AdministratorAuthorizationHandler<TUser>(
    UserManager<TUser> userMgr,
    SiteSettingsService<SiteSettings> siteSettingsService
) : AdministratorAuthorizationHandlerBase<TUser, int, SiteSettings>( userMgr,
    siteSettingsService )
where TUser : IdentityUser<int>, IAdministrator
{
    private bool _routeLoginsToAdmin = siteSettingsService.Current.DevelopmentSettings
                                                          .RouteLoginsToAdminEmail;

    protected override void SiteSettingsServiceOnChanged()
    {
        base.SiteSettingsServiceOnChanged();

        // ReSharper disable once RedundantCheckBeforeAssignment
        if( _routeLoginsToAdmin
            != SiteSettingsService.Current.DevelopmentSettings.RouteLoginsToAdminEmail )
            _routeLoginsToAdmin = SiteSettingsService.Current.DevelopmentSettings
                                                     .RouteLoginsToAdminEmail;
    }

    protected override bool MeetsAdministratorRequirement( TUser member ) =>
        base.MeetsAdministratorRequirement( member ) && !_routeLoginsToAdmin;
}
