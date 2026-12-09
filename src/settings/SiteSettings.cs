#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// SiteSettings.cs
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

using System.Text.RegularExpressions;


using J4JSoftware.BlazorSupport;
using J4JSoftware.BlazorSupport.Services;

namespace J4JSoftware.BlazorEmailBased;

public record SiteSettings : SiteSettingsBase, IMaintenanceModeSupported
{
    public const int DefaultItemsPerPage = 5;
    public const int DefaultLoginLinkLifetimeMinutes = 15;

    public required string SiteName { get; init; }
    public required string TagLine { get; init; }

    public required string DefaultConnection { get; init; }

    public int ItemsPerPage
    {
        get;
        set => field = value <= 0 ? DefaultItemsPerPage : value;
    }

    public required string EmailServiceName { get; init; }
    public required string SiteEmail { get; init; }
    public required string SuperUserEmail { get; init; }

    public bool MaintenanceModeEnabled { get; init; }
    public string MaintenanceLink { get; init; } = "/Maintenance";

    public IdColorSettings IdColorSettings { get; set; } = null!;
    public string BackgroundColor { get; private set; } = "#FFFFFF";
    public OklchColor? FirstIdComplement { get; private set; }

    public int LoginLinkLifetimeMinutes
    {
        get;
        set => field = value < 1 ? DefaultLoginLinkLifetimeMinutes : value;
    }

    public required DevelopmentSettings DevelopmentSettings { get; init; }
    public LinuxSettings LinuxSettings { get; init; } = null!;

    public RouteEmailsToAdmin GetAdminImpersonation()
    {
        if( !DevelopmentSettings.RouteLoginsToSuperUserEmail )
            return RouteEmailsToAdmin.Offline;

        return string.IsNullOrWhiteSpace( SuperUserEmail )
            ? RouteEmailsToAdmin.AdminEmailUndefined
            : RouteEmailsToAdmin.Online;
    }

    public void OnBackgroundColorChanged( string globalsPath )
    {
        try
        {
            var css = File.ReadAllText( globalsPath );

            var match = Regex.Match( css,
                                     @$"{IdColorSettings.BackgroundColorCssClass}:\s*([^;]+);" );
            BackgroundColor = match.Groups[ 1 ].Value.Trim();
        }
        catch
        {
            BackgroundColor = "#FFFFFF";
        }

        var lchBackground = OkLchColorExtensions.TextToOklchColor( BackgroundColor );

        FirstIdComplement = lchBackground.ToSafeComplement();
    }
}
