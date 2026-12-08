#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// EmailBasedLayout.razor.cs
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

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace J4JSoftware.BlazorEmailBased.Components.Layout;

public partial class EmailBasedLayout
{
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = null!;
    
    [EditorRequired, Parameter]
    public Func<Task<string>> GetUserDisplayNameAsync { get; set; } = null!;

    [Parameter] public RenderFragment? NextEventFragment { get; set; }
    [Parameter] public RenderFragment? SideBarFragment { get; set; }
    [Parameter] public RenderFragment? SideBarAdminFragment { get; set; }

    private string? _userName;
    public SiteSettings? SiteSettings { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        NextEvent.Changed += OnNextScheduledEventChanged;

        SiteSettings = Settings.Current;
        Settings.Changed += OnSiteSettingsChanged;

        AuthStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;

        await RefreshUserNameAsync();
    }
    private void OnAuthenticationStateChanged(Task<AuthenticationState> task)
    {
        _ = InvokeAsync(async () =>
        {
            await RefreshUserNameAsync();
            StateHasChanged();
        });
    }

    private async Task RefreshUserNameAsync()
    {
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        _userName = authState.User.Identity?.IsAuthenticated == true
            ? await GetUserDisplayNameAsync()
            : null;
    }
    private void OnSiteSettingsChanged()
    {
        if( SiteSettings == Settings.Current )
            return;

        SiteSettings = Settings.Current;
        _ = InvokeAsync( StateHasChanged );
    }

    protected override async Task OnParametersSetAsync()
    {
        _userName = await GetUserDisplayNameAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        OklchServices.GenerateIdComplements([
            .. await AppConfig.GetUserIdsAsync()
        ]);
    }

    private void OnNextScheduledEventChanged()
    {
        try
        {
            _ = InvokeAsync( StateHasChanged );
        }
        catch
        {
            // ignored
        }
    }

    public void Dispose()
    {
        AuthStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        Settings.Changed -= OnSiteSettingsChanged;
        NextEvent.Changed -= OnNextScheduledEventChanged;
    }
}
