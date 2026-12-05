#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// ProgramSupport.cs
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

using System.Runtime.InteropServices;
using System.Text;


using J4JSoftware.BlazorEmailBased.Services;
using J4JSoftware.BlazorSupport.Middleware;
using J4JSoftware.BlazorSupport.Services;


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace J4JSoftware.BlazorEmailBased;

public static class ProgramSupport
{
    public static void PreBuild()
    {
        // added to explicitly include required code pages under linux
        if( RuntimeInformation.IsOSPlatform( OSPlatform.Linux ) )
            Encoding.RegisterProvider( CodePagesEncodingProvider.Instance );
    }

    public static WebApplicationBuilder AddServices<TUser, TDbContext>(
        this WebApplicationBuilder builder,
        string settingsSectionName = "SiteSettings"
    )
    where TUser : IdentityUser<int>, IAdministrator
    where TDbContext : DbContext
    {
        var siteSettingsSection = builder.Configuration.GetSection( settingsSectionName );
        var siteSettings = siteSettingsSection.Get<SiteSettings>()
                           ?? throw new
                               InvalidOperationException( $"Missing configuration for {settingsSectionName}" );

        // Optional: keep your startup check, or use ValidateOnStart() below
        if( !siteSettingsSection.Exists() )
            throw new
                InvalidOperationException( $"Missing configuration for {settingsSectionName}" );

        builder.Services.Configure<SiteSettings>( siteSettingsSection );
        builder.Services.AddSingleton<SiteSettingsService<SiteSettings>>();

        // Add this to persist keys to a special directory
        // under linux.
        if( RuntimeInformation.IsOSPlatform( OSPlatform.Linux ) )
        {
            builder.Services.AddDataProtection()
                   .PersistKeysToFileSystem( new DirectoryInfo( siteSettings.LinuxSettings
                                                .KeyPath ) )
                   .SetApplicationName( siteSettings.LinuxSettings.AppName );
        }

        // need to do this as a two-step to get a single, shared instance
        // as both an IHostedService and injection
        builder.Services.AddSingleton<OklchServices>();

        builder.Services.AddRazorComponents().AddInteractiveServerComponents();

        builder.Services.AddSingleton<IEmailService, ExchangeEmailService>();
        builder.Services
               .AddSingleton<IHtmlEmailTemplateService, HtmlEmailTemplateService>();

        builder.Services.AddDbContextFactory<TDbContext>( options =>
        {
            options.UseSqlite( siteSettings.DefaultConnection );

            if( !siteSettings.DevelopmentSettings.EnableEfCoreLogging )
                return;

            options.LogTo( Console.WriteLine,
                           [DbLoggerCategory.Database.Command.Name],
                           LogLevel.Information )
                   .EnableSensitiveDataLogging();
        } );

        builder.Services.AddCascadingAuthenticationState();

        builder.Services.AddAuthorizationBuilder()
               .AddPolicy( AdministratorRequirement.PolicyName,
                           policy =>
                               policy.RequireAuthenticatedUser()
                                     .AddRequirements( new AdministratorRequirement() ) )
               .AddPolicy( ConditionalAdminRequirement.PolicyName,
                           p => p.RequireAuthenticatedUser()
                                 .AddRequirements( new ConditionalAdminRequirement() ) );

        //builder.Services.AddAuthorization( options =>
        //{
        //    options.AddPolicy( AdministratorRequirement.PolicyName,
        //                       policy =>
        //                           policy.RequireAuthenticatedUser()
        //                                 .AddRequirements( new AdministratorRequirement() ) );

        //    options.AddPolicy( ConditionalAdminRequirement.PolicyName,
        //                       p =>
        //                           p.RequireAuthenticatedUser()
        //                            .AddRequirements( new ConditionalAdminRequirement() ) );
        //} );

        builder.Services
               .AddScoped<IAuthorizationHandler,
                    AdministratorAuthorizationHandler<TUser, int>>();
        builder.Services.AddScoped<IAuthorizationHandler, ConditionalAdminHandler>();

        builder.Services
               .AddIdentityCore<
                    TUser>( options =>
                {
                    options.SignIn.RequireConfirmedAccount = true;
                } )
               .AddRoles<IdentityRole<int>>()
               .AddEntityFrameworkStores<TDbContext>()
               .AddDefaultTokenProviders()
               .AddTokenProvider<
                    PasswordlessLoginTokenProvider<TUser>>( PasswordlessLoginTokenProvider
                                                               <TUser>.ProviderName )
               .AddSignInManager();

        builder.Services.AddAuthentication( IdentityConstants.ApplicationScheme )
               .AddIdentityCookies();

        builder.Services.ConfigureApplicationCookie( options =>
        {
            options.ExpireTimeSpan =
                TimeSpan.FromMinutes( siteSettings.LoginLinkLifetimeMinutes );
            options.SlidingExpiration = true;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.LoginPath = "/";
            options.AccessDeniedPath = "/Static/unauthorized.html";

            options.Events.OnRedirectToLogin = ctx =>
            {
                if( IsBlazorSignalROrApi( ctx.HttpContext ) )
                    ctx.HttpContext.Response.StatusCode = 401;
                else ctx.HttpContext.Response.Redirect( ctx.RedirectUri );

                return Task.CompletedTask;
            };

            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                if( IsBlazorSignalROrApi( ctx.HttpContext ) )
                    ctx.HttpContext.Response.StatusCode = 403;
                else ctx.HttpContext.Response.Redirect( ctx.RedirectUri );

                return Task.CompletedTask;
            };
        } );

        builder.Services.AddHttpContextAccessor();

        // only needed to run under debian
        if( RuntimeInformation.IsOSPlatform( OSPlatform.Linux ) )
        {
            builder.Services.Configure<ForwardedHeadersOptions>( options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                                           | ForwardedHeaders.XForwardedProto;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            } );
        }

        builder.Services.AddScoped<ILoginTokenService<TUser>, LoginTokenService<TUser>>();
        builder.Services
               .AddScoped<IDeliveryEmailService<TUser>, DeliveryEmailService<TUser>>();
        builder.Services.AddScoped<NextScheduledEvent>();

        return builder;
    }

    public static WebApplication ConfigureWebApplication(
        this WebApplicationBuilder builder
    )
    {
        var app = builder.Build();

        // using a reverse proxy on debian trixie obviates the
        // need to have asp.net handle https redirection
        if( RuntimeInformation.IsOSPlatform( OSPlatform.Linux ) )
            app.UseForwardedHeaders(); // FIRST

        // Configure the HTTP request pipeline.
        if( !app.Environment.IsDevelopment() )
        {
            app.UseExceptionHandler( "/Error", true );
            app.UseHsts();
        }

        // DO NOT UseHttpsRedirection() on Linux behind proxy
        if( !RuntimeInformation.IsOSPlatform( OSPlatform.Linux )
            && !app.Environment.IsDevelopment() )
            app.UseHttpsRedirection();

        // Keep MapStaticAssets for your CSS/JS frameworks
        app.MapStaticAssets();

        // Fall back to standard disk serving for your custom HTML pages
        app.UseStaticFiles( new StaticFileOptions
        {
            FileProvider =
                new PhysicalFileProvider( Path.Combine( builder
                                                       .Environment.ContentRootPath,
                                                        "Static" ) ),
            RequestPath = "/Static"
        } );

        app.UseMiddleware<MaintenanceMiddleware<SiteSettings>>();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();

        return app;
    }

    private static bool IsBlazorSignalROrApi( HttpContext ctx )
    {
        if( ctx.Request.Path.StartsWithSegments( "/_blazor" ) )
            return true;

        return string.Equals( ctx.Request.Headers.XRequestedWith,
                              "XMLHttpRequest",
                              StringComparison.OrdinalIgnoreCase )
               || ctx.Request.Headers.Accept.ToString()
                     .Contains( "application/json", StringComparison.OrdinalIgnoreCase );
    }
}
