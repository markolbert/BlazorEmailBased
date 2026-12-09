#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// DeliveryEmailService.cs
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

public interface IDeliveryEmailService<in TUser>
where TUser : IdentityUser<int>
{
    Task<string?> GetDeliveryEmailAsync( TUser enteredUser );
}

public class DeliveryEmailService<TUser> : IDeliveryEmailService<TUser>, IDisposable
where TUser : IdentityUser<int>
{
    private readonly UserManager<TUser> _userMgr;
    private readonly SiteSettingsService<SiteSettings> _siteSettingsService;

    private bool _routeLoginsToSuperUser;
    private string _superUserEmail;

    public DeliveryEmailService(
        UserManager<TUser> userMgr,
        SiteSettingsService<SiteSettings> siteSettingsService
    )
    {
        _userMgr = userMgr;
        _siteSettingsService = siteSettingsService;

        _superUserEmail = siteSettingsService.Current.SuperUserEmail;
        _routeLoginsToSuperUser = siteSettingsService.Current.DevelopmentSettings
                                                      .RouteLoginsToSuperUserEmail;

        _siteSettingsService.Changed += SiteSettingsServiceOnChanged;
    }

    private void SiteSettingsServiceOnChanged()
    {
        // ReSharper disable once RedundantCheckBeforeAssignment
        if( _routeLoginsToSuperUser
            != _siteSettingsService.Current.DevelopmentSettings.RouteLoginsToSuperUserEmail )
            _routeLoginsToSuperUser = _siteSettingsService.Current.DevelopmentSettings
               .RouteLoginsToSuperUserEmail;

        // ReSharper disable once RedundantCheckBeforeAssignment
        if( !_superUserEmail.Equals( _siteSettingsService.Current.SuperUserEmail,
                                 StringComparison.OrdinalIgnoreCase ) )
            _superUserEmail = _siteSettingsService.Current.SuperUserEmail;
    }

    public async Task<string?> GetDeliveryEmailAsync( TUser enteredUser )
    {
        if( !_routeLoginsToSuperUser || string.IsNullOrEmpty( _superUserEmail ) )
            return enteredUser.Email;

        var retVal = await _userMgr.FindByEmailAsync( _superUserEmail );

        return retVal != null && await _userMgr.IsInRoleAsync( retVal, "Administrator" )
            ? retVal.Email
            : null;
    }

    public void Dispose()
    {
        GC.SuppressFinalize( this );
        _userMgr.Dispose();
        _siteSettingsService.Changed -= SiteSettingsServiceOnChanged;
    }
}
