# ADR-028: Hostel Out-Pass Retention and Refused-Attempt Audit

## Status

Accepted on 2026-12-24 by the user (card answer "12 months after leaving"). It refines [ADR-016](ADR-016-Change-Audit-For-Commercial-Records.md)
for the change audit of out-passes and [ADR-026](ADR-026-Row-Level-Security-And-Tenant-Column.md) for the purge, which runs across schools.

## Date

2026-12-24

## Context

A hostel out-pass (EDP-72, EDP-89) records a boarder's leave, the guardian who collects them, the consent and the return. The
rows hold a minor's data. Until now nothing deleted them, the change audit kept every write (with the reason text), and a
refused guardian left no trace. The privacy review (EDP-89) asked for a retention rule, and the docs marked retention periods
as TODO for the maintainer.

## Decision

1. **Retention period.** A boarder's out-passes are kept while the boarder is enrolled, then deleted **12 months after the
   boarder leaves the school**. The date of leaving is the latest `Withdrawn` or `TransferredOut` status change (its effective
   date). The period is the setting `HostelOutPassRetention:RetentionMonths`, default 12. A student whose current status is
   not final is never purged. A boarder with no recorded leaving date keeps their passes (fail closed).
2. **Purge job.** `HostelOutPassRetentionJob` runs daily at `HostelOutPassRetention:Schedule` (UTC, default 01:30), as the master
   tenant on its own scope, like the other jobs. It deletes the rows through EF Core, so the change audit records each
   removal. It logs only the number of passes removed. It deletes nothing by hand and is idempotent.
3. **Reason text.** The change audit hides `HostelOutPass.Reason` in its entries (as it does for names and phone numbers,
   ADR-023). New entries say the field changed, never what it said. Entries written before this decision are not altered.
4. **Refused attempts.** A guardian who may not collect a boarder is recorded as a `HostelOutPassRefused` security event
   (outcome Failure, target the boarder or the pass) before the 403, SEC-LOG-03.

## Consequences

- Passes are removed for good 12 months after a boarder leaves. Restoring one needs a backup; the change audit keeps the
  removal but not the reason text.
- Existing change audit entries that already hold reason text are not changed. A backfill would need a separate decision.
- The period is a legal and privacy choice. If legal advice gives another period, change the setting; deleted rows cannot be
  restored.
- Backups of the database expire on their own schedule, which is a platform decision (SEC-PII-06, still TODO for backups).
