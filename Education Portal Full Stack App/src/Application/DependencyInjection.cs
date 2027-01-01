using System.Reflection;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<EducationPortal.Application.Common.Interfaces.IModuleAccess, EducationPortal.Application.Modules.Common.ModuleAccess>();
        builder.Services.AddScoped<EducationPortal.Application.Common.Interfaces.IRoleRights, EducationPortal.Application.SchoolRoles.Common.RoleRights>();
        builder.Services.AddScoped<EducationPortal.Application.Common.Security.IRequestAuthorizer, EducationPortal.Application.Common.Security.RequestAuthorizer>();
        builder.Services.AddScoped<EducationPortal.Application.Common.Security.IFamilyAccountRule, EducationPortal.Application.Common.Security.FamilyAccountRule>();
        builder.Services.AddScoped<EducationPortal.Application.Common.Security.IPortalPersonaRule, EducationPortal.Application.Common.Security.PortalPersonaRule>();
        builder.Services.AddScoped<EducationPortal.Application.Exams.Common.IMarkSheetReaders, EducationPortal.Application.Exams.Common.MarkSheetReaders>();
        builder.Services.AddScoped<EducationPortal.Application.Exams.Common.AccountNameReader>();
        builder.Services.AddScoped<EducationPortal.Application.Common.Security.IRequestRules, EducationPortal.Application.Common.Security.RequestRules>();
        builder.Services.AddScoped<EducationPortal.Application.Campuses.Common.CampusAccess>();
        builder.Services.AddScoped<EducationPortal.Application.Common.Interfaces.ICampusAccess, EducationPortal.Application.Mcp.Common.TokenCampusAccess>();
        builder.Services.AddSingleton<EducationPortal.Application.Common.Interfaces.IPaymentProvider, EducationPortal.Application.Invoices.Common.ManualPaymentProvider>();

        // The daily subscription lifecycle (ADR-015). Bad settings stop the app at start-up rather than at 01:00.
        builder.Services.AddOptions<EducationPortal.Application.Subscriptions.Lifecycle.SubscriptionLifecycleOptions>()
            .Bind(builder.Configuration.GetSection(EducationPortal.Application.Subscriptions.Lifecycle.SubscriptionLifecycleOptions.SectionName))
            .Validate(
                o => System.ComponentModel.DataAnnotations.Validator.TryValidateObject(o, new System.ComponentModel.DataAnnotations.ValidationContext(o), null, validateAllProperties: true),
                "The SubscriptionLifecycle settings are not valid: GracePeriodDays 0 to 90, ReminderDays distinct and 1 to 365, Schedule set.")
            .ValidateOnStart();
        builder.Services.AddScoped<EducationPortal.Application.Subscriptions.Lifecycle.SubscriptionLifecycle>();
        builder.Services.AddScoped<EducationPortal.Application.Communication.Common.AudienceRecipients>();
        builder.Services.AddScoped<EducationPortal.Application.Communication.Common.StaffClearanceAlertRecipients>();
        builder.Services.AddScoped<EducationPortal.Application.Households.Common.GuardianPhoneKeys>();
        builder.Services.AddScoped<EducationPortal.Application.Households.Common.SiblingHouseholdFinder>();
        builder.Services.AddScoped<EducationPortal.Application.Households.Common.AdmissionHouseholdPlacer>();
        builder.Services.AddScoped<EducationPortal.Application.Households.Common.GuardianLinker>();
        builder.Services.AddScoped<EducationPortal.Application.Fees.Common.OpeningArrearsAccess>();
        builder.Services.AddScoped<EducationPortal.Application.Fees.Common.OpeningArrearsIssuer>();
        builder.Services.AddScoped<EducationPortal.Application.Academics.Commands.PromoteStudents.GraduatingStudentMarker>();
        builder.Services.AddScoped<EducationPortal.Application.Attendance.Common.AttendanceSectionScope>();
        builder.Services.AddScoped<EducationPortal.Application.Overview.Common.OverviewCampusScope>();


        builder.Services.AddScoped<EducationPortal.Application.Dashboard.Cards.DashboardCardScope>();
        builder.Services.AddScoped<EducationPortal.Application.Dashboard.Cards.ClearanceExpiryCard>();
        builder.Services.AddScoped<EducationPortal.Application.Dashboard.Cards.FeeAgingCards>();
        builder.Services.AddScoped<EducationPortal.Application.Dashboard.Cards.FeeCollectionCards>();
        builder.Services.AddScoped<EducationPortal.Application.Dashboard.Cards.FeeCollectionRateCard>();
        builder.Services.AddScoped<EducationPortal.Application.Dashboard.Cards.PayoutDriftCard>();

        builder.Services.AddScoped<EducationPortal.Application.Academics.Commands.PromoteStudents.PromotionSectionPlacement>();

        builder.Services.AddScoped<EducationPortal.Application.Mcp.Common.IMcpSwitches, EducationPortal.Application.Mcp.Common.McpSwitches>();
        builder.Services.AddScoped<EducationPortal.Application.Mcp.Common.IApiTokenOwnerRule, EducationPortal.Application.Mcp.Common.ApiTokenOwnerRule>();
        builder.Services.AddScoped<EducationPortal.Application.Mcp.Common.IMcpCaller, EducationPortal.Application.Mcp.Common.McpCaller>();
        builder.Services.AddScoped<EducationPortal.Application.Mcp.Common.IApiTokenVerifier, EducationPortal.Application.Mcp.Common.ApiTokenVerifier>();
        builder.Services.AddScoped<EducationPortal.Application.Mcp.Tools.IMcpToolAccess, EducationPortal.Application.Mcp.Tools.McpToolAccess>();
        builder.Services.AddScoped<EducationPortal.Application.Mcp.Tools.IMcpToolRunner, EducationPortal.Application.Mcp.Tools.McpToolRunner>();
        builder.Services.AddScoped<EducationPortal.Application.Mcp.Tools.IMcpToolRecorder, EducationPortal.Application.Mcp.Tools.McpToolRecorder>();
        foreach (var tool in Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => !t.IsAbstract && typeof(EducationPortal.Application.Mcp.Tools.IMcpTool).IsAssignableFrom(t)))
        {
            builder.Services.AddScoped(typeof(EducationPortal.Application.Mcp.Tools.IMcpTool), tool);
        }

        // Every use case is a plain service named ...Handler (ADR-025). Each is registered here so a controller can inject it.
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Handler", StringComparison.Ordinal)))
        {
            builder.Services.AddScoped(type);
        }

        builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        EducationPortal.Application.Common.Localization.ValidationLocalization.Configure();

    }
}
