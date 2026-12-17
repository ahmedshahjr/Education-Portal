namespace EducationPortal.Application.Common.Security;

/// <summary>
/// Marks a command that still runs while its school is in Read-Only Restricted Mode (EDP-21): sign-in, sign-out, changing
/// the password and uploading a renewed lease. Every other command of an offline school is refused while restricted.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AllowWhileRestrictedAttribute : Attribute
{
}
