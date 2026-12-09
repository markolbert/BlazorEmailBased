#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// AdministratorAuthorizationHandler.cs
//
// This file is part of JumpForJoy Software's BlazorEmailBased package.
// 
// BlazorEmailBased is free software: you can redistribute it and/or modify it 
// under the terms of the GNU General Public License as published by the 
// Free Software Foundation, either version 3 of the License, or 
// (at your option) any later version.
// 
// BlazorEmailBased is distributed in the hope that it will be useful, but 
// WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY 
// or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License 
// for more details.
// 
// You should have received a copy of the GNU General Public License along 
// with BlazorEmailBased. If not, see <https://www.gnu.org/licenses/>.
#endregion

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
                                                          .RouteLoginsToSuperUserEmail;

    protected override void SiteSettingsServiceOnChanged()
    {
        base.SiteSettingsServiceOnChanged();

        // ReSharper disable once RedundantCheckBeforeAssignment
        if( _routeLoginsToAdmin
            != SiteSettingsService.Current.DevelopmentSettings.RouteLoginsToSuperUserEmail )
            _routeLoginsToAdmin = SiteSettingsService.Current.DevelopmentSettings
                                                     .RouteLoginsToSuperUserEmail;
    }

    protected override bool MeetsAdministratorRequirement( TUser member ) =>
        base.MeetsAdministratorRequirement( member ) && !_routeLoginsToAdmin;
}
