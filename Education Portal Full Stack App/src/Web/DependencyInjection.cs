using System.Diagnostics;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Subscriptions.Lifecycle;
using EducationPortal.Web.Filters;
using EducationPortal.Web.Infrastructure;
using EducationPortal.Web.Jobs;
using EducationPortal.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Quartz;

using EducationPortal.Web.Mcp;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddWebServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.AddScoped<IUser, CurrentUser>();

        builder.Services.AddScoped<CurrentTenant>();
        builder.Services.AddScoped<ICurrentTenant>(provider => provider.GetRequiredService<CurrentTenant>());

        builder.Services.AddHttpContextAccessor();

        builder.AddSubscriptionLifecycleJob();
        builder.AddHostelOutPassRetentionJob();
        builder.AddHomeworkSubmissionRetentionJob();
        builder.AddStudentAchievementRetentionJob();
        builder.AddStaffClearanceAlertJob();
        builder.AddOutboxDispatchJob();
        builder.AddFeePostingJob();
        builder.AddFeeLateFineJob();

        // Each request is answered in one of the languages of its school's country (TenantRequestLocalization).
        builder.Services.AddTenantRequestLocalization();
        builder.Services.AddScoped<IRequestTimeZone, RequestTimeZone>();

        builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

        builder.Services.AddProblemDetails(options =>
        {
            // The trace id lets support find the logs for a failed request (SEC-WEB-06).
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
        });

        // Enums travel by name only (ENG-ENUM-01), for example "Logo": the API stays readable, Angular gets named enums,
        // and the numbers the database stores stay private. Numbers are refused (allowIntegerValues: false), so a client
        // cannot send "2" or an undefined "99".
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

        // Customise default API behaviour
        builder.Services.Configure<ApiBehaviorOptions>(options =>
            options.SuppressModelStateInvalidFilter = true);

        // Controllers (ADR-025). The cross-cutting rules are global filters, run in the order of FilterOrder. The
        // antiforgery check is an attribute on each controller (ValidateAntiforgeryToken), not global.
        // The controllers live in this assembly. It is named here because a test host's entry assembly is the test project.
        builder.Services.AddControllers(options =>
            {
                options.Filters.Add(new TypeFilterAttribute(typeof(LoggingFilter)) { Order = FilterOrder.Logging });
                options.Filters.Add(new TypeFilterAttribute(typeof(UnhandledExceptionFilter)) { Order = FilterOrder.UnhandledException });
                options.Filters.Add(new TypeFilterAttribute(typeof(PerformanceFilter)) { Order = FilterOrder.Performance });
                // The API speaks JSON only: MVC would otherwise also offer text/plain and text/json.
                options.Filters.Add(new ProducesAttribute("application/json"));
            })
            .AddApplicationPart(typeof(ControllerOperationIdTransformer).Assembly)
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddOpenApi(options =>
        {
            options.AddOperationTransformer<ControllerOperationIdTransformer>();
            options.AddOperationTransformer<ApiExceptionOperationTransformer>();
            options.AddOperationTransformer<MultipartFormOperationTransformer>();
            options.AddSchemaTransformer<FormFileSchemaTransformer>();
        });

        builder.Services.AddAntiforgery(options =>
        {
            // The header that Angular sends the request token in (SEC-WEB-03).
            options.HeaderName = AntiforgeryTokenCookie.HeaderName;
            options.Cookie.Name = "__Host-Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        builder.Services.AddHsts(options =>
        {
            // One year, including subdomains (SEC-WEB-01).
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
        });

        builder.AddMcpHost();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            var signInPermitLimit = builder.Configuration.GetValue<int>("RateLimiting:SignInPermitLimit", 5);
            var schoolRequestPermitLimit = builder.Configuration.GetValue<int>("RateLimiting:SchoolRequestPermitLimit", 5);
            var publicEnquiryPermitLimit = builder.Configuration.GetValue<int>("RateLimiting:PublicEnquiryPermitLimit", 10);

            // Sign-in attempts per client address and minute (SEC-WEB-07). Each account is protected separately by
            // the lockout in Identity.
            options.AddPolicy(RateLimitPolicies.SignIn, context => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = signInPermitLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));

            // Public school requests per client address and hour (SEC-WEB-07). Kept apart from sign-in so spam cannot lock out sign-ins.
            options.AddPolicy(RateLimitPolicies.SchoolRequest, context => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = schoolRequestPermitLimit,
                    Window = TimeSpan.FromHours(1),
                    QueueLimit = 0,
                }));

            // Enquiries from a public page per client address and hour (SEC-WEB-07). Separate from the other policies.
            options.AddPolicy(RateLimitPolicies.PublicEnquiry, context => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = publicEnquiryPermitLimit,
                    Window = TimeSpan.FromHours(1),
                    QueueLimit = 0,
                }));
        });

        builder.Services.Configure<KestrelServerOptions>(options =>
        {
            // Do not advertise the server software (SEC-WEB-09), and cap request bodies at 1 MB (SEC-WEB-07).
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = 1024 * 1024;
        });
    }

    /// <summary>
    /// The daily staff clearance expiry check (EDP-53), at 01:30 UTC. It always runs: it has no settings, and a run that finds
    /// no clearance expiring queues nothing.
    /// </summary>
    private static void AddStaffClearanceAlertJob(this IHostApplicationBuilder builder)
    {
        builder.Services.AddQuartz(quartz =>
        {
            quartz.AddJob<StaffClearanceAlertJob>(job => job.WithIdentity(StaffClearanceAlertJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(StaffClearanceAlertJob.Key)
                .WithIdentity(StaffClearanceAlertJob.DailyTrigger)
                .WithCronSchedule(StaffClearanceAlertJob.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });

        builder.Services.AddQuartzHostedService(quartz => quartz.WaitForJobsToComplete = true);
    }

    /// <summary>
    /// Schedules the fee posting job every five minutes (EDP-46). With <c>FeePosting:Enabled</c> false nothing is scheduled,
    /// so tests post by calling the job by hand.
    /// </summary>
    private static void AddFeePostingJob(this IHostApplicationBuilder builder)
    {
        if (!builder.Configuration.GetValue("FeePosting:Enabled", true))
        {
            return;
        }

        builder.Services.AddQuartz(quartz =>
        {
            quartz.AddJob<FeePostingJob>(job => job.WithIdentity(FeePostingJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(FeePostingJob.Key)
                .WithIdentity(FeePostingJob.FiveMinuteTrigger)
                .WithCronSchedule(FeePostingJob.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });

        builder.Services.AddQuartzHostedService(quartz => quartz.WaitForJobsToComplete = true);
    }

    /// <summary>
    /// Schedules the daily late fine sweep of student fees (EDP-41). With <c>FeeLateFines:Enabled</c> false nothing is
    /// scheduled, so tests sweep by calling the job by hand.
    /// </summary>
    private static void AddFeeLateFineJob(this IHostApplicationBuilder builder)
    {
        if (!builder.Configuration.GetValue("FeeLateFines:Enabled", true))
        {
            return;
        }

        builder.Services.AddQuartz(quartz =>
        {
            quartz.AddJob<FeeLateFineJob>(job => job.WithIdentity(FeeLateFineJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(FeeLateFineJob.Key)
                .WithIdentity(FeeLateFineJob.DailyTrigger)
                .WithCronSchedule(FeeLateFineJob.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });

        builder.Services.AddQuartzHostedService(quartz => quartz.WaitForJobsToComplete = true);
    }

    /// <summary>
    /// Schedules the outbox dispatch job every minute (T-011.1). With <c>OutboxDispatch:Enabled</c> false nothing is scheduled,
    /// so tests dispatch by calling the job by hand.
    /// </summary>
    private static void AddOutboxDispatchJob(this IHostApplicationBuilder builder)
    {
        if (!builder.Configuration.GetValue("OutboxDispatch:Enabled", true))
        {
            return;
        }

        builder.Services.AddQuartz(quartz =>
        {
            quartz.AddJob<OutboxDispatchJob>(job => job.WithIdentity(OutboxDispatchJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(OutboxDispatchJob.Key)
                .WithIdentity(OutboxDispatchJob.MinuteTrigger)
                .WithCronSchedule(OutboxDispatchJob.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });

        builder.Services.AddQuartzHostedService(quartz => quartz.WaitForJobsToComplete = true);
    }

    /// <summary>
    /// Schedules the daily hostel out-pass retention purge (EDP-89, ADR-028) with Quartz.NET. With
    /// <c>HostelOutPassRetention:Enabled</c> false nothing is scheduled.
    /// </summary>
    private static void AddHostelOutPassRetentionJob(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<HostelOutPassRetentionOptions>()
            .Bind(builder.Configuration.GetSection(HostelOutPassRetentionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        var options = builder.Configuration.GetSection(HostelOutPassRetentionOptions.SectionName).Get<HostelOutPassRetentionOptions>()
            ?? new HostelOutPassRetentionOptions();

        builder.Services.AddQuartz(quartz =>
        {
            if (!options.Enabled)
            {
                return;
            }

            quartz.AddJob<HostelOutPassRetentionJob>(job => job.WithIdentity(HostelOutPassRetentionJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(HostelOutPassRetentionJob.Key)
                .WithIdentity(HostelOutPassRetentionJob.DailyTrigger)
                .WithCronSchedule(options.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });
    }

    /// <summary>
    /// Schedules the daily achievement retention purge (EDP-62) at <c>StudentAchievementRetention:Schedule</c>, in UTC. With
    /// <c>StudentAchievementRetention:Enabled</c> false nothing is scheduled.
    /// </summary>
    private static void AddStudentAchievementRetentionJob(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<StudentAchievementRetentionOptions>()
            .Bind(builder.Configuration.GetSection(StudentAchievementRetentionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        var options = builder.Configuration.GetSection(StudentAchievementRetentionOptions.SectionName).Get<StudentAchievementRetentionOptions>()
            ?? new StudentAchievementRetentionOptions();

        builder.Services.AddQuartz(quartz =>
        {
            if (!options.Enabled)
            {
                return;
            }

            quartz.AddJob<StudentAchievementRetentionJob>(job => job.WithIdentity(StudentAchievementRetentionJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(StudentAchievementRetentionJob.Key)
                .WithIdentity(StudentAchievementRetentionJob.DailyTrigger)
                .WithCronSchedule(options.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });
    }

    /// <summary>
    /// Schedules the daily homework retention purge (EDP-61) with Quartz.NET. With
    /// <c>HomeworkSubmissionRetention:Enabled</c> false nothing is scheduled.
    /// </summary>
    private static void AddHomeworkSubmissionRetentionJob(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<HomeworkSubmissionRetentionOptions>()
            .Bind(builder.Configuration.GetSection(HomeworkSubmissionRetentionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        var options = builder.Configuration.GetSection(HomeworkSubmissionRetentionOptions.SectionName).Get<HomeworkSubmissionRetentionOptions>()
            ?? new HomeworkSubmissionRetentionOptions();

        builder.Services.AddQuartz(quartz =>
        {
            if (!options.Enabled)
            {
                return;
            }

            quartz.AddJob<HomeworkSubmissionRetentionJob>(job => job.WithIdentity(HomeworkSubmissionRetentionJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(HomeworkSubmissionRetentionJob.Key)
                .WithIdentity(HomeworkSubmissionRetentionJob.DailyTrigger)
                .WithCronSchedule(options.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });
    }

    /// <summary>
    /// Schedules the daily subscription lifecycle job with Quartz.NET (ADR-015). Quartz keeps its schedule in memory: each
    /// API instance runs the job, which is safe because a second run changes nothing. With
    /// <c>SubscriptionLifecycle:Enabled</c> false nothing is scheduled.
    /// </summary>
    private static void AddSubscriptionLifecycleJob(this IHostApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection(SubscriptionLifecycleOptions.SectionName).Get<SubscriptionLifecycleOptions>()
            ?? new SubscriptionLifecycleOptions();

        builder.Services.AddQuartz(quartz =>
        {
            if (!options.Enabled)
            {
                return;
            }

            quartz.AddJob<SubscriptionLifecycleJob>(job => job.WithIdentity(SubscriptionLifecycleJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(SubscriptionLifecycleJob.Key)
                .WithIdentity(SubscriptionLifecycleJob.DailyTrigger)
                // UTC, so the run does not move with daylight saving.
                .WithCronSchedule(options.Schedule, cron => cron.InTimeZone(TimeZoneInfo.Utc)));
        });

        builder.Services.AddQuartzHostedService(quartz => quartz.WaitForJobsToComplete = true);
    }
}
