# ADR-028: Offline License Leases and Read-Only Restricted Mode

## Status

Accepted on 2026-12-17 for EDP-21 (T-019), Phase 3 of the roadmap. It is not part of the MVP and is off on cloud tenants.

## Date

2026-12-17

## Context

Some schools run a campus server on site with intermittent internet. Their subscription and module entitlements must be
verified offline, and an unpaid campus must not keep operating with full write access. A lease is a short-lived signed
statement from the cloud control plane. The campus server must verify it without calling home, and must not accept an old
or replayed lease, a lease for another school, or a lease after the device clock was turned back.

## Decision

- **Signed leases (ES256).** A lease is a compact JWS signed with ECDSA P-256 (`ES256`). The private key stays with the
  cloud control plane in the secret store (ADR-006). The campus server pins only public keys in configuration
  (`Licensing:VerificationKeys`, selected by `kid`, so keys can rotate). The algorithm is fixed to `ES256`; any other
  `alg` is refused, so no header can downgrade the check.
- **Claims checked on upload.** The school's public id must match (`tenant_public_id`), the sequence number must be above
  the stored one (`sequence_number`, anti-replay), and the device clock must not be behind the last observed time by more
  than 5 minutes (`LicenseRules.ClockSkewTolerance`). A refused lease is audited with its reason.
- **Append-only history.** `LicenseLease` rows are never edited or deleted. One lease per sequence number per school is
  enforced by a unique index. The lease in force is the one with the highest sequence number.
- **Read-Only Restricted Mode.** The status of a school is computed from its lease and clock (`LicenseRules.Evaluate`):
  `Missing`, `Expired` and `ClockRollback` restrict it. A restricted school refuses every operational command with 403 and
  the code `LICENSE_RESTRICTED`. Reads, sign-in, sign-out, password change and the upload of a renewed lease still run.
- **Where the guard runs.** `RequestRules.CheckAsync` calls `ILicenseGate` for every command (a request type in a
  `Commands` namespace, ADR-025) of a school that is not the master tenant. Exemption is explicit: the
  `[AllowWhileRestricted]` attribute, so nothing is exempt by accident. Only schools with offline deployment on are checked
  beyond one read of their state. The master tenant sets offline deployment per school, and every refusal is audited.
- **Clock tracking.** `LicenseState.LastObservedUtc` only moves forward. It is updated by the status read and by a lease
  upload, so a rollback is detected on the next read.

## Consequences

- A lease is refused until the key id is pinned in configuration. With no key pinned, every lease is refused (fail closed).
- Restricted Mode is evaluated on every command of an offline school, which costs one small read. Cloud schools pay one read.
- No grace period after expiry. A lease that expires restricts writes at once. The ticket did not define a grace period,
  so the decision is recorded here: the school gets 14 days of warning (`ExpiringSoon`) instead, and renewal is a single
  upload. A grace period can be added later as a new rule in `LicenseRules.Evaluate` with its own test.
- Entitled modules are stored and returned, but module access is not yet narrowed by the lease. That follows in EDP-22
  (hybrid sync) or a later ticket.
- The restricted-mode banner shows on every school page, and the lease panel sits on the subscription page (Angular).
