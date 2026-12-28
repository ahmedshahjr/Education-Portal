namespace EducationPortal.Web.Infrastructure;

public static class RateLimitPolicies
{
    /// <summary>Sign-in attempts, counted per client address and minute (SEC-WEB-07).</summary>
    public const string SignIn = "sign-in";

    /// <summary>Public school requests, counted per client address and hour (SEC-WEB-07).</summary>
    public const string SchoolRequest = "school-request";

    /// <summary>Enquiries sent from a school's public page, counted per client address and hour (SEC-WEB-07).</summary>
    public const string PublicEnquiry = "public-enquiry";
}
