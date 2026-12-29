using System.Security.Cryptography;
using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A staff member's profile photo (the table <c>StaffPhotos</c>, EDP-52), one per profile. The type is read from the file's
/// first bytes, never from its name or the content type the browser sent (SEC-INPUT-04).
/// </summary>
public class StaffPhoto : BaseAuditableEntity, ITenantOwned
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public const int VersionLength = 16;

    private StaffPhoto()
    {
        // For EF Core.
        ContentType = string.Empty;
        Content = [];
        Version = string.Empty;
    }

    public static StaffPhoto Create(int schoolId, int campusId, int staffProfileId, byte[] content)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(staffProfileId);

        var photo = new StaffPhoto { SchoolId = schoolId, CampusId = campusId, StaffProfileId = staffProfileId };
        photo.Replace(content);
        return photo;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StaffProfileId { get; private set; }

    public string ContentType { get; private set; }

    public byte[] Content { get; private set; }

    /// <summary>Changes with the content, so clients can put it in the image URL to skip stale copies.</summary>
    public string Version { get; private set; }

    public void Replace(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var detected = content.Length is > 0 and <= MaxBytes ? BrandingImageRules.DetectContentType(content) : null;
        if (detected is not (BrandingImageRules.Png or BrandingImageRules.Jpeg or BrandingImageRules.WebP))
        {
            throw new ArgumentException("The file is not a PNG, JPEG or WebP image of at most 2 MB.", nameof(content));
        }

        ContentType = detected;
        Content = content;
        Version = Convert.ToHexStringLower(SHA256.HashData(content))[..VersionLength];
    }
}
