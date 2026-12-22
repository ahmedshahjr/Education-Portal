namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// The address (scheme and host) the current request came in on, such as <c>https://school1.com</c>. Tenant resolution has
/// already refused any host that is not a school's or the master's, so the value is safe to put in a link that is emailed.
/// </summary>
public interface IRequestOrigin
{
    string Origin { get; }
}
