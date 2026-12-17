namespace EducationPortal.Domain.Enums;

/// <summary>Why an uploaded licence lease was refused (EDP-21). Returned by name in the API error.</summary>
public enum LicenseLeaseRejectReason
{
    /// <summary>The payload is not a compact ES256 token with a valid JSON header and claims.</summary>
    Malformed = 1,

    /// <summary>The header names an algorithm other than ES256 (no downgrade).</summary>
    AlgorithmNotAllowed = 2,

    /// <summary>The key id is not one of the pinned verification keys.</summary>
    UnknownKey = 3,

    /// <summary>The ES256 signature does not verify against the pinned key.</summary>
    BadSignature = 4,

    /// <summary>The lease belongs to another school (blocks cross-tenant replay).</summary>
    WrongTenant = 5,

    /// <summary>The sequence number is not higher than the stored lease's (anti-replay, anti-downgrade).</summary>
    Replay = 6,

    /// <summary>The device clock is behind the last observed time beyond the skew tolerance.</summary>
    ClockRollback = 7,
}
