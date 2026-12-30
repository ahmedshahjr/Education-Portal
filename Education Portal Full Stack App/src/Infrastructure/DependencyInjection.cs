using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DevelopmentData.Common;
using EducationPortal.Application.Common.Security;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.DevelopmentData;
using EducationPortal.Infrastructure.Data.Locations;
using EducationPortal.Infrastructure.Data.Interceptors;
using EducationPortal.Infrastructure.Data.Tenancy;
using EducationPortal.Infrastructure.Identity;
using EducationPortal.Infrastructure.Security;
using EducationPortal.Infrastructure.Localization;
using EducationPortal.Infrastructure.Email;
using EducationPortal.Infrastructure.Messaging;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IHostApplicationBuilder builder)
    {
        // The application connects as the restricted runtime role, never as the owner (SEC-CFG-04, ADR-026).
        var connectionString = DatabaseConnections.Runtime(builder.Configuration);
        Guard.Against.NullOrWhiteSpace(connectionString, message: $"Connection string '{Services.Database}' not found.");

        // Excel reading and writing for the bulk student import (EDP-32). Stateless, so one instance serves every request.
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IStudentWorkbook, EducationPortal.Infrastructure.StudentImport.ClosedXmlStudentWorkbook>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.INoDuesCertificateRenderer, EducationPortal.Infrastructure.Documents.PdfSharpNoDuesCertificateRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.ITransferCertificateRenderer, EducationPortal.Infrastructure.Documents.PdfSharpTransferCertificateRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IOfferLetterRenderer, EducationPortal.Infrastructure.Documents.PdfSharpOfferLetterRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IPayslipRenderer, EducationPortal.Infrastructure.Documents.PdfPayslipRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IFeeInvoicePdfRenderer, EducationPortal.Infrastructure.Documents.FeeInvoiceRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IRouteRosterPdfRenderer, EducationPortal.Infrastructure.Documents.PdfSharpRouteRosterRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IFeeReceiptPdfRenderer, EducationPortal.Infrastructure.Documents.PdfSharpFeeReceiptRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IPublishedResultRenderer, EducationPortal.Infrastructure.Documents.ReportCardPdfRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IFinancialStatementPdfRenderer, EducationPortal.Infrastructure.Documents.PdfSharpFinancialStatementRenderer>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IFinancialStatementExcelWriter, EducationPortal.Infrastructure.StudentImport.ClosedXmlFinancialStatementWorkbook>();

        // Homework files are scanned by ClamAV when it is configured; otherwise uploads are refused (fail closed, EDP-61).
        builder.Services.Configure<EducationPortal.Infrastructure.Scanning.ClamAvOptions>(builder.Configuration.GetSection(EducationPortal.Infrastructure.Scanning.ClamAvOptions.SectionName));
        if (!string.IsNullOrWhiteSpace(builder.Configuration[$"{EducationPortal.Infrastructure.Scanning.ClamAvOptions.SectionName}:Host"]))
        {
            builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IHomeworkFileScanner, EducationPortal.Infrastructure.Scanning.ClamAvHomeworkFileScanner>();
        }
        else
        {
            builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IHomeworkFileScanner, EducationPortal.Infrastructure.Scanning.NotConfiguredHomeworkFileScanner>();
        }

        builder.Services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        // Every commercial change with its old and new values, in the same save (ADR-016).
        builder.Services.AddScoped<ISaveChangesInterceptor, ChangeAuditInterceptor>();
        // Sets the tenant of each database connection, which the row-level security policies read (ADR-026).
        builder.Services.AddScoped<TenantSessionSync>();
        builder.Services.AddScoped<IDbConnectionInterceptor, TenantSessionInterceptor>();
        builder.Services.AddScoped<IDbCommandInterceptor, TenantCommandInterceptor>();
        builder.Services.AddScoped<TenantSystemScope>();
        builder.Services.AddScoped<ITenantSystemScope>(provider => provider.GetRequiredService<TenantSystemScope>());

        builder.Services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.AddInterceptors(sp.GetServices<IDbConnectionInterceptor>());
            options.AddInterceptors(sp.GetServices<IDbCommandInterceptor>());
            options.UseNpgsql(connectionString);
            options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        builder.EnrichNpgsqlDbContext<ApplicationDbContext>();

        builder.Services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        builder.Services.AddScoped<DevelopmentDataSeeder>();
        builder.Services.AddScoped<LocationDataImporter>();
        builder.Services.AddScoped<CountryPackSeeder>();
        builder.Services.AddScoped<IDevelopmentDataGenerator, DevelopmentDataGenerator>();

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<IModuleEntitlementStore, ModuleEntitlementStore>();
        builder.Services.AddSingleton<ISchoolCountryPackStore, SchoolCountryPackStore>();
        builder.Services.AddScoped<IReceiptNumberSequence, ReceiptNumberSequence>();

        AddIdentity(builder.Services);

        builder.Services.AddScoped<IApiTokenVersions, ApiTokenVersions>();
        builder.Services.AddScoped<IAccountPrincipals, AccountPrincipals>();
        builder.Services.AddScoped<IPasswordStepUp, PasswordStepUp>();
        ConfigureSessions(builder.Services);

        builder.Services.AddTransient<IIdentityService, IdentityService>();
        builder.Services.AddScoped<IRequestOrigin, RequestOrigin>();
        builder.Services.AddScoped<ISecurityAuditLog, SecurityAuditLog>();
        builder.Services.AddScoped<IFieldEncryptor, AeadFieldEncryptor>();
        builder.Services.AddScoped<IBlindIndexHasher, BlindIndexHasher>();
        builder.Services.AddScoped<ITenantResolver, TenantResolver>();
        builder.Services.AddScoped<ITenantLocaleSettings, TenantLocaleSettings>();

        // One secret store for the environment, shared by all schools (ADR-006).
        builder.Services.AddSecretsManagement(builder.Configuration);

        // Outgoing email (T-011.1). Without an SMTP host nothing is sent and the outbox records each failure.
        builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
        builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
        builder.Services.AddOptions<WhatsAppOptions>().BindConfiguration(WhatsAppOptions.SectionName);
        builder.Services.AddHttpClient<IWhatsAppSender, WhatsAppCloudSender>();
        builder.Services.AddTransient<ISmsSender, NotConfiguredSmsSender>();
    }

    private static void AddIdentity(IServiceCollection services)
    {
        services.AddAuthentication(options =>
            {
                options.DefaultScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddIdentityCookies();

        // Every endpoint needs an authenticated user unless it opts out explicitly (SEC-AUTHN-01).
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                // SEC-AUTHN-03: a length rule and no composition rules. The minimum is 15 characters, because a
                // password can be the only factor for students and parents.
                options.Password.RequiredLength = PasswordRules.MinimumLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;

                // SEC-AUTHN-05: three failed sign-ins lock the account for 30 minutes.
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 3;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30);

                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<PasswordPolicyValidator>();

        // A password reset link works for 30 minutes (EDP-51). The default is a day.
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(30));
    }

    private static void ConfigureSessions(IServiceCollection services)
    {
        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            // Check the stamp on every request, so a signed-out or disabled user is rejected on the next request
            // (SEC-AUTHN-07, SEC-AUTHN-08).
            options.ValidationInterval = TimeSpan.Zero;

            // The stamp check rebuilds the session's principal on every request. The mark of a school that signed in on the master
            // tenant's domain is not in the account, so it is carried over from the signed cookie. The tenant session check
            // then still decides, on every request, whether the school may be used there.
            options.OnRefreshingPrincipal = context =>
            {
                var hosted = context.CurrentPrincipal?.FindFirst(TenantClaimTypes.HostedOnMaster);

                if (hosted is not null && context.NewPrincipal?.Identities.FirstOrDefault() is { } identity)
                {
                    identity.AddClaim(new System.Security.Claims.Claim(hosted.Type, hosted.Value));
                }

                return Task.CompletedTask;
            };
        });

        services.PostConfigureAll<CookieAuthenticationOptions>(options =>
        {
            // Applies to every cookie scheme that Identity adds (SEC-AUTHN-06).
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            // The __Host- prefix makes browsers require Secure, Path=/ and no Domain attribute, so the cookie stays
            // on one host and is never sent to another school's domain (SEC-AUTHN-06).
            options.Cookie.Name = "__Host-EducationPortal";
            options.Cookie.Path = "/";
            options.Cookie.IsEssential = true;

            // Idle timeout of 15 minutes that slides with each request (SEC-AUTHN-07).
            options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
            options.SlidingExpiration = true;

            // The API answers with status codes instead of redirecting to a login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };

            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            // Keep the handlers that Identity set, and add the 12-hour absolute lifetime (SEC-AUTHN-07).
            var previousSigningIn = options.Events.OnSigningIn;
            options.Events.OnSigningIn = async context =>
            {
                var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
                SessionLifetime.MarkSignedIn(context.Properties, now);

                if (previousSigningIn is not null)
                {
                    await previousSigningIn(context);
                }
            };

            var previousValidatePrincipal = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();

                if (!SessionLifetime.IsWithinAbsoluteLifetime(context.Properties, now))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    return;
                }

                if (previousValidatePrincipal is not null)
                {
                    await previousValidatePrincipal(context);
                }
            };
        });
    }
}
