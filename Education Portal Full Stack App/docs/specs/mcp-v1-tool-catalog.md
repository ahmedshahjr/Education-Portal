# MCP v1: personal-data matrix and read-only tool catalog

Part of [ADR-029](../decisions/ADR-029-MCP-Server-Auth-And-Tool-Catalog.md). Catalog version **1**. Changing a tool's name,
input or output, or moving a field to a more open column of the matrix, is a change to this file in the same pull request.

## 1. Personal-data matrix

**Allowed:** returned as is. **Masked:** all but the last two characters replaced by `*`. **Forbidden:** never in any tool
output, log or audit row. There is no unmasking scope in v1. A field that is not listed is forbidden.

| Subject | Allowed | Masked | Forbidden |
|---|---|---|---|
| Students (`mcp:students:read`) | public id, name, admission number, roll number, campus, class, section, academic year, status, admission date | phone numbers, email | date of birth, gender, address, city, nationality, religion, photo, documents, previous school, government ids (CNIC, Emirates ID, passport, B-Form), health and special needs, safeguarding and discipline notes, marks, grades, assessments, individual attendance, fee balance |
| Guardians | none | phone numbers, email | names, relationship, government ids, address, occupation, income |
| Staff | counts only | none | names, contact details, government ids, date of birth, salary, payroll, bank account and IBAN, leave reasons, performance and clearance records, photo |
| Finance (`mcp:finance:read`) | school and campus totals: billed, collected, outstanding by age bucket, number of defaulters, currency | none | per-student or per-household balances, receipts, invoices, payment references, bank and card data, concessions |
| Admissions | counts by status and class level | none | child and parent names, contacts, notes, documents |
| Accounts and secrets | none | none | passwords, hashes, tokens, API keys, session ids, internal `int` ids |

## 2. Common rules

- Ids are public `Guid`s (ADR-008). Enums travel by name. Dates are `yyyy-MM-dd`; instants are UTC.
- Inputs are C# records; the SDK publishes their JSON Schema. Unknown properties are refused.
- Lists take `page` (integer, 1 or more, default 1) and `pageSize` (1 to 50, default 20; `search_students` 1 to 25,
  default 10) and return `{ items, page, pageSize, total }`.
- A tool is listed only when the token has its scopes and the owner has its module and View right now; a call to any
  other tool is refused by the MCP pipeline with the same check, before the handler. The handler then applies the campus
  rules. Where the handler returns everything, the tool slices the page after it, which costs the same
  as today's screen. Move paging into the query when a tool proves slow.
- Each tool is one class that checks the named request with `IRequestRules`, calls its handler and maps the result. A tool
  reads nothing else: no `DbContext` and no SQL. Note that `GetEnabledModulesQuery` and `GetDashboardKpisQuery` carry no
  `[Authorize]` attribute, so `IRequestRules` checks nothing for them: the pipeline's authentication and, for the fee tool,
  its module and View check are what protect them.

## 3. Tools

Every tool needs `mcp:read`; extra scopes are listed. `?` marks an optional property.

| Tool | Extra scope | Module, View right | Request | Input | Output |
|---|---|---|---|---|---|
| `list_enabled_modules` | | none | `GetEnabledModulesQuery` | `{}` | `{ modules: ModuleCode[] }` |
| `list_campuses` | | Campus | `GetCampusesQuery` (the handler gains a campus filter) | paging | items `{ id, name, code, kind, genderPolicy }` |
| `get_school_summary` | | Campus | `GetSchoolOverviewQuery` | `{ campusId? }` | `{ campuses: [{ campusId, campusName, students?, staff?, enrolments? }] }` |
| `list_academic_terms` | | AcademicSetup | `GetAcademicYearsQuery` | paging | items `{ id, name, startDate, endDate, isCurrent, status, terms: [{ id, name, sequence, startDate, endDate }] }` |
| `get_admissions_summary` | | Admissions | `GetAdmissionEnquiriesQuery` | `{ campusId?, submittedFrom?, submittedTo? }` | `{ total, byStatus: [{ status, count }], byLevel: [{ level, count }] }` |
| `search_students` | `mcp:students:read` | Students | `GetStudentDirectoryQuery` | `{ search?, campusId?, status?, grade?, sectionId?, academicYear?, page?, pageSize? }` | items `{ id, name, admissionNumber?, rollNumber?, campusName?, classLevel?, academicYear?, status, guardianPhoneMasked }` |
| `get_student_overview` | `mcp:students:read` | Students | `GetStudentProfileQuery` | `{ studentId }` | `{ id, name, campusId?, classLevel?, status, admissionDate, phoneMasked?, guardianPhoneMasked }` (campus and class from the current enrolment) |
| `list_sections` | | Attendance | `GetSectionsQuery` | paging | items `{ sectionId, name, level, academicYear, campusId, campusName }` |
| `get_attendance_summary` | | Attendance | `GetDailyRegisterQuery` | `{ sectionId, date }` | `{ sectionId, sectionName, date, saved, locked, present, absent, late, excused, halfDay, percentage?, holidayTitle? }` (no student rows) |
| `list_timetable_slots` | | Timetable | `GetTimetableSlotsQuery` | `{ courseId?, page?, pageSize? }` | items `{ id, courseId, courseName, day, start, end, campusId?, room? }` |
| `list_homework_assignments` | | Lms | `GetAssignmentsQuery` | `{ courseId?, page?, pageSize? }` | items `{ id, courseId, campusId, title, publishedAt, dueAt, submittedCount }` (no instructions); `truncated` is true without `courseId` when the query's 200-row cap was reached |
| `list_exam_terms` | | Exams | `GetExamTermsQuery` | `{ campusId?, page?, pageSize? }` | items `{ id, name, academicYear, campusId, campusName, paperCount, approvedCount, isPublished }` |
| `get_fee_collection_summary` | `mcp:finance:read` | Fees | `GetDashboardKpisQuery` (view `Accountant`) | `{ campusId?, fromDate?, toDate? }` | `{ cards: [{ key, totals: [{ currencyCode, amount }] }] }`, only cards whose `module` is Fees (the view also holds Accounting cards); passing `campusId` also needs Students View today |
| `list_overdue_fee_summary` | `mcp:finance:read` | Fees | `GetFeeAgingReportQuery` | `{ campusId? }` | `{ currencyCode?, buckets: [{ bucket, count, amount }], studentsOverdue }` (students with an overdue amount; no student rows) |

`search_students` must not match on the guardian's phone: an AI client could rebuild a masked number from hits and
misses. `GetStudentDirectoryQuery` gains a flag, set by the tool and never bound from a request (like `CampusRight`), and a
test searches for a phone fragment and expects nothing.

Period data locks limit writes, not reads, so they change nothing here except for `create_draft_enquiry`, which runs the enquiry use case and so its data lock. A query that takes no campus argument but returns
rows of several campuses must still respect the token's campuses, and each tool has a test for that.

## 3a. Write tool (EDP-105, amends the v1 catalog)

| Tool | Extra scope | Module, right | Request | Input | Output |
|---|---|---|---|---|---|
| `create_draft_enquiry` | `mcp:write:draft` | Admissions, Create | `CreateAdmissionEnquiryCommand` with `RetryId` | `{ idempotencyKey (8 to 100 characters), campusId, channel (Phone or InPerson), dateOfBirth, childName, parentName, phone, level?, email?, message? }` | `{ id, status: "New" }` |

The same `idempotencyKey` with the same child and phone returns the first enquiry and makes no second row; the same key with
other details is refused (`VALIDATION_FAILED` on `idempotencyKey`). The key is hashed with the token and the tool name, so
two tokens never share one. Its input is the enquiry's own personal data, which the client sends on purpose; the output holds
no personal data. Destructive, fee-settlement, payroll and role tools stay out of v1.

## 4. Tests each tool needs

Valid call; page size boundaries; another school (token and record); another campus (owner and token limit); module off;
missing right; missing scope; and an assertion that no forbidden field appears in the serialised output.
