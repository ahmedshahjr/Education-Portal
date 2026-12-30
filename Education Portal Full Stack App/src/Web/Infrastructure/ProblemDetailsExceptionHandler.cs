using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace EducationPortal.Web.Infrastructure;

/// <summary>
/// Converts well-known application exceptions into RFC 9457 <see cref="ProblemDetails"/> responses. Each response
/// carries a trace id (SEC-WEB-06). <see cref="ValidationException"/> → 400, <see cref="NotFoundException"/> → 404,
/// <see cref="UnauthorizedAccessException"/> → 401, <see cref="ForbiddenAccessException"/> → 403 and
/// <see cref="BadHttpRequestException"/> → its own status code (usually 400). A 403 is also written
/// to the security audit log (SEC-LOG-03). Unrecognised exceptions are not handled here and fall through to the default handler.
/// </summary>
/// <para>
/// Titles are in the request's language (<see cref="TenantRequestLocalization"/>), from the resource files in
/// <c>Resources/Infrastructure</c>; English is the key and the fallback.
/// </para>
public class ProblemDetailsExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IStringLocalizer<ProblemDetailsExceptionHandler> localizer) : IExceptionHandler
{
    private const int MaxTargetLength = 128;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // This handler runs outside the localization middleware, which has already restored the thread's culture, so
        // the request's culture is applied again here. The change is local to this async call.
        if (httpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture is { } requestCulture)
        {
            CultureInfo.CurrentCulture = requestCulture.Culture;
            CultureInfo.CurrentUICulture = requestCulture.UICulture;
        }

        var (statusCode, problemDetails) = exception switch
        {
            ValidationException ve => (StatusCodes.Status400BadRequest, (ProblemDetails)new ValidationProblemDetails(ve.Errors)
            {
                Title = localizer["One or more validation errors occurred."],
                Status = StatusCodes.Status400BadRequest,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            }),
            NotFoundException ne => (StatusCodes.Status404NotFound, new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Title = localizer["The specified resource was not found."],
                Detail = ne.Message
            }),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = localizer["Unauthorized"],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2"
            }),
            // A request the framework could not bind, for example a form without a valid antiforgery token or a missing
            // parameter. The framework's message is not returned (SEC-WEB-06).
            BadHttpRequestException bad => (bad.StatusCode, new ProblemDetails
            {
                Status = bad.StatusCode,
                Title = localizer["The request is not valid."],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            }),
            // A person with no identity number on file (EDP-27): 404 with a code, so the client can say so.
            IdentityNumberNotRecordedException => (StatusCodes.Status404NotFound, new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Title = localizer["The specified resource was not found."],
                Extensions = { ["code"] = IdentityNumberNotRecordedException.ErrorCode },
            }),
            ModuleNotEnabledException notEnabled => (StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = localizer["Forbidden"],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                Extensions =
                {
                    ["code"] = ModuleNotEnabledException.ErrorCode,
                    ["module"] = notEnabled.ModuleCode.ToString(),
                },
            }),
            RegionFeatureNotEnabledException regionRefused => (StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = localizer["Forbidden"],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                Extensions =
                {
                    ["code"] = RegionFeatureNotEnabledException.ErrorCode,
                    ["feature"] = regionRefused.Feature,
                },
            }),
            // A verified identity number is read-only (EDP-27). 409: the request conflicts with the stored state.
            IdentityNumberVerifiedException verified => (StatusCodes.Status409Conflict, new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = localizer["The identity number is verified and cannot be changed."],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                Extensions =
                {
                    ["code"] = IdentityNumberVerifiedException.ErrorCode,
                },
            }),
            // Another request is recording the same offline operation (EDP-69). 409: send the batch again.
            SyncOperationInProgressException syncBusy => (StatusCodes.Status409Conflict, new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = localizer["The operation is being applied by another request. Send the batch again."],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                Extensions =
                {
                    ["code"] = SyncOperationInProgressException.ErrorCode,
                },
            }),
            // A write inside a closed period (EDP-6). 422: the request is well formed but the period is locked.
            DataLockViolationException locked => (StatusCodes.Status422UnprocessableEntity, new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = localizer["The period is closed for this section."],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.21",
                Extensions =
                {
                    ["code"] = DataLockViolationException.ErrorCode,
                    ["section"] = locked.Section.ToString(),
                    ["cutoffDate"] = locked.CutoffDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                },
            }),
            // A gated duty without a verified, unexpired clearance (EDP-53). 422: the request is valid but the person is not cleared.
            ClearanceRequiredException clearance => (StatusCodes.Status422UnprocessableEntity, new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = localizer["A verified clearance that has not expired is required for this duty."],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.21",
                Extensions =
                {
                    ["code"] = ClearanceRequiredException.ErrorCode,
                    ["clearanceType"] = clearance.Type.ToString(),
                    ["field"] = clearance.Field,
                },
            }),
            // The secret store or the malware scanner is not configured or does not answer (EDP-112, EDP-113). The reason is
            // in the log only (SEC-WEB-06).
            ServiceUnavailableException or SecretProviderException => (StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = localizer["A service this action needs is not available. Nothing was saved. Contact your administrator."],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.6.4",
                Extensions = { ["code"] = ServiceUnavailableException.ErrorCode },
            }),
            PasswordChangeRequiredException => (StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = localizer["Forbidden"],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                Extensions = { ["code"] = PasswordChangeRequiredException.ErrorCode },
            }),
            ForbiddenAccessException => (StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = localizer["Forbidden"],
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4"
            }),
            _ => (-1, null)
        };

        if (problemDetails is null) return false;

        if (exception is ForbiddenAccessException)
        {
            await httpContext.RequestServices.GetRequiredService<ISecurityAuditLog>().WriteAsync(
                SecurityAuditEventType.AccessDenied,
                SecurityAuditOutcome.Failure,
                targetType: "Endpoint",
                targetId: Truncate(httpContext.GetEndpoint()?.DisplayName));
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception,
        });
    }

    private static string? Truncate(string? value)
    {
        return value is null || value.Length <= MaxTargetLength ? value : value[..MaxTargetLength];
    }
}
