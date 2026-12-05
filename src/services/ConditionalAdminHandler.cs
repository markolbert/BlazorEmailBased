#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// ConditionalAdminHandler.cs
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


using Microsoft.AspNetCore.Authorization;

namespace J4JSoftware.BlazorEmailBased.Services;

public class ConditionalAdminHandler : AuthorizationHandler<ConditionalAdminRequirement>,
                                       IDisposable
{
    private readonly SiteSettingsService<SiteSettings> _siteSettingsService;

    private bool _restrictNonAdmins;

    public ConditionalAdminHandler(
        SiteSettingsService<SiteSettings> siteSettingsService
    )
    {
        _siteSettingsService = siteSettingsService;

        _restrictNonAdmins =
            _siteSettingsService.Current.DevelopmentSettings.RestrictNonAdmins;

        _siteSettingsService.Changed += SiteSettingsServiceOnChanged;
    }

    private void SiteSettingsServiceOnChanged()
    {
        // ReSharper disable once RedundantCheckBeforeAssignment
        if( _restrictNonAdmins
            != _siteSettingsService.Current.DevelopmentSettings.RestrictNonAdmins )
            _restrictNonAdmins = _siteSettingsService.Current.DevelopmentSettings
                                                     .RestrictNonAdmins;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ConditionalAdminRequirement requirement
    )
    {
        if( !_restrictNonAdmins )
        {
            // flag off: everyone passes, no admin check
            context.Succeed( requirement );
            return Task.CompletedTask;
        }

        // flag on: only Administrators pass
        if( context.User.Identity?.IsAuthenticated == true
            && context.User.IsInRole( "Administrator" ) )
            context.Succeed( requirement );

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        GC.SuppressFinalize( this );

        _siteSettingsService.Changed -= SiteSettingsServiceOnChanged;
    }
}
