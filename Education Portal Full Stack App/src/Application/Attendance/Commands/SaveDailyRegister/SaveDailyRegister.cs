using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Attendance.Commands.SaveDailyRegister;

/// <summary>One student's status in a register.</summary>
public sealed record AttendanceMarkInput(Guid StudentId, AttendanceStatus Status, string? Remarks);

/// <summary>
/// Saves the daily register of a section for a day (EDP-33). The marks must cover the whole active roll of the section, each student
/// once; the register is created on the first save and updated after. A teacher assigned to the section (or an administrator) saves it, the
/// date is not in the future, and the period lock of the campus is respected. A student marked Absent queues an absence alert for
/// each guardian with academic notices on, once per student, guardian and day. Needs the Attendance module and the Create right
/// (Edit to change a register that exists).
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.Create)]
public record SaveDailyRegisterCommand
{
    public Guid SectionId { get; init; }

    public DateOnly Date { get; init; }

    public IReadOnlyList<AttendanceMarkInput> Marks { get; init; } = [];

    /// <summary>Required when a saved mark changes status (EDP-34). Stored with each change.</summary>
    public string? CorrectionReason { get; init; }
}

public class SaveDailyRegisterCommandValidator : AbstractValidator<SaveDailyRegisterCommand>
{
    public SaveDailyRegisterCommandValidator()
    {
        RuleFor(c => c.SectionId).NotEmpty();
        RuleFor(c => c.Marks).NotEmpty();
        RuleForEach(c => c.Marks).ChildRules(mark =>
        {
            mark.RuleFor(m => m.StudentId).NotEmpty();
            mark.RuleFor(m => m.Status).IsInEnum();
            mark.RuleFor(m => m.Remarks).MaximumLength(AttendanceMark.RemarksMaxLength);
        });
        RuleFor(c => c.CorrectionReason).MaximumLength(AttendanceCorrectionAudit.ReasonMaxLength);
    }
}

public class SaveDailyRegisterCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public SaveDailyRegisterCommandHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task<Guid> Handle(SaveDailyRegisterCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        var sectionId = await _context.Sections.ResolveIdAsync(request.SectionId, cancellationToken);
        var section = await _context.Sections.AsNoTracking()
            .Where(s => s.Id == sectionId)
            .Select(s => new { s.CampusId })
            .SingleAsync(cancellationToken);
        await RegisterTeachingRules.EnsureCanRegisterAsync(_context, _identityService, _user, sectionId, _campusAccess, _clock, cancellationToken);
        await _campusAccess.EnsureCampusAsync(section.CampusId, ModuleCode.Attendance, AccessRight.Create, cancellationToken);

        if (request.Date > await SchoolDate.TodayAsync(_context, _clock, schoolId, cancellationToken))
        {
            throw CalendarRules.Invalid(nameof(request.Date), ValidationMessages.AttendanceDateInFuture);
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, section.CampusId, DataLockSection.AttendanceStudentDaily, request.Date, cancellationToken);

        var roster = await AttendanceRoster.ActiveStudents(_context, sectionId).ToListAsync(cancellationToken);
        var rosterByPublicId = roster.ToDictionary(r => r.PublicId);
        var submitted = request.Marks.Select(m => m.StudentId).ToList();
        if (submitted.Any(id => !rosterByPublicId.ContainsKey(id)))
        {
            throw CalendarRules.Invalid(nameof(request.Marks), ValidationMessages.SectionStudentNotEnrolled);
        }

        if (submitted.Distinct().Count() != submitted.Count)
        {
            throw CalendarRules.Invalid(nameof(request.Marks), ValidationMessages.AttendanceDuplicateStudent);
        }

        if (submitted.Count != roster.Count)
        {
            throw CalendarRules.Invalid(nameof(request.Marks), ValidationMessages.AttendanceRosterChanged);
        }

        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        var campusId = section.CampusId;
        var date = request.Date;

        return await _context.ExecuteInTransactionAsync(async token =>
        {
            var register = await _context.AttendanceRegisters.FirstOrDefaultAsync(r => r.SectionId == sectionId && r.Date == date, token);
            if (register is null)
            {
                register = AttendanceRegister.Create(schoolId, campusId, sectionId, date, personId);
                _context.AttendanceRegisters.Add(register);
            }
            else
            {
                await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Attendance, AccessRight.Edit, token);
                if (register.IsLocked)
                {
                    throw CalendarRules.Invalid(nameof(request.Marks), ValidationMessages.AttendanceRegisterLocked);
                }

                register.MarkedBy(personId);
            }

            // The register needs its key before its marks can point at it.
            await _context.SaveChangesAsync(token);

            var existingMarks = await _context.AttendanceMarks
                .Where(m => m.RegisterId == register.Id)
                .ToDictionaryAsync(m => m.StudentUserDetailsId, token);

            var now = _clock.GetUtcNow();
            var reason = request.CorrectionReason?.Trim();
            foreach (var input in request.Marks)
            {
                var studentId = rosterByPublicId[input.StudentId].Id;
                if (existingMarks.TryGetValue(studentId, out var mark))
                {
                    if (mark.Status != input.Status)
                    {
                        if (string.IsNullOrEmpty(reason))
                        {
                            throw CalendarRules.Invalid(nameof(request.CorrectionReason), ValidationMessages.AttendanceCorrectionReasonRequired);
                        }

                        // Every change of a saved mark is kept, with its old and new status and the reason (EDP-34).
                        _context.AttendanceCorrectionAudits.Add(AttendanceCorrectionAudit.Record(
                            schoolId, campusId, register.Id, studentId, mark.Status, input.Status, reason, personId, now));
                    }

                    mark.Change(input.Status, input.Remarks);
                }
                else
                {
                    _context.AttendanceMarks.Add(AttendanceMark.Create(schoolId, register.Id, studentId, input.Status, input.Remarks));
                }
            }

            await QueueAbsenceAlertsAsync(schoolId, campusId, date, request.Marks, rosterByPublicId, token);
            await _context.SaveChangesAsync(token);
            return register.PublicId;
        }, cancellationToken);
    }

    /// <summary>Queues one alert per guardian of each absent student, skipping the ones already queued for that day.</summary>
    private async Task QueueAbsenceAlertsAsync(
        int schoolId,
        int campusId,
        DateOnly date,
        IReadOnlyList<AttendanceMarkInput> marks,
        IReadOnlyDictionary<Guid, RosterRow> rosterByPublicId,
        CancellationToken cancellationToken)
    {
        var absentStudentIds = marks
            .Where(m => m.Status == AttendanceStatus.Absent)
            .Select(m => rosterByPublicId[m.StudentId].Id)
            .ToList();
        if (absentStudentIds.Count == 0)
        {
            return;
        }

        var guardians = await _context.ParentStudents.AsNoTracking()
            .Where(p => p.ReceivesAcademicNotices && absentStudentIds.Contains(p.StudentUserDetailsId))
            .Select(p => new { p.StudentUserDetailsId, p.ParentUserDetailsId })
            .ToListAsync(cancellationToken);

        var alreadyQueued = (await _context.AttendanceAbsenceAlerts.AsNoTracking()
            .Where(a => a.Date == date && absentStudentIds.Contains(a.StudentUserDetailsId))
            .Select(a => new { a.StudentUserDetailsId, a.GuardianUserDetailsId })
            .ToListAsync(cancellationToken))
            .Select(a => (a.StudentUserDetailsId, a.GuardianUserDetailsId))
            .ToHashSet();

        var language = await GuardianNoticeMessage.SchoolLanguageAsync(_context, schoolId, cancellationToken);
        var (subject, body) = GuardianNoticeMessage.AbsenceAlert(language, date);
        var now = _clock.GetUtcNow();
        foreach (var guardian in guardians)
        {
            if (alreadyQueued.Add((guardian.StudentUserDetailsId, guardian.ParentUserDetailsId)))
            {
                _context.AttendanceAbsenceAlerts.Add(
                    AttendanceAbsenceAlert.Queue(schoolId, campusId, guardian.StudentUserDetailsId, guardian.ParentUserDetailsId, date));

                // The guardian hears of the absence in the inbox and by email (EDP-13). The key holds the day, the student and the guardian,
                // so the same absence is never queued twice.
                await GuardianMessages.QueueForGuardianAsync(
                    _context,
                    _identityService,
                    schoolId,
                    guardian.ParentUserDetailsId,
                    subject,
                    body,
                    $"absence:{date:yyyyMMdd}:{guardian.StudentUserDetailsId}:{guardian.ParentUserDetailsId}",
                    now,
                    cancellationToken);
            }
        }
    }
}
