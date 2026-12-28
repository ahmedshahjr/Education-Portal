namespace EducationPortal.Application.Common.Models;

/// <summary>The account a password reset is for: its id and the address the reset link is sent to.</summary>
public sealed record PasswordResetAccount(string UserId, string Email);
