namespace EducationPortal.Application.Common.Interfaces;

public interface IApiTokenVersions
{
    /// <summary>The account's current token version, or null when there is no such account.</summary>
    Task<int?> GetAsync(string userId);
}
