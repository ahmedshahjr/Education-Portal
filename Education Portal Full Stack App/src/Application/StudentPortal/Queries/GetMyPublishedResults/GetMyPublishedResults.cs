using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;

/// <summary>One subject of a student's published result: the marks obtained of the maximum, and whether it passed.</summary>
public sealed record MyResultSubjectDto(string Subject, decimal Obtained, decimal Maximum, bool Passed);

/// <summary>A student's result in one published exam term: the subjects, the total and the percentage.</summary>
public sealed record MyTermResultDto(
    Guid ExamTermId,
    string ExamTermName,
    string AcademicYear,
    IReadOnlyList<MyResultSubjectDto> Subjects,
    decimal Total,
    decimal Maximum,
    decimal Percentage,
    DateTimeOffset? PublishedAt);

/// <summary>
/// The signed-in student's own published results (EDP-64). Only the student's own enrolments are read, only approved mark sheets of
/// published terms, and only terms on campuses the user may view in the Exams module. A draft, submitted or returned mark is never
/// shown. An account that is not a student's sees no results. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMyPublishedResultsQuery
{
    public const int SubjectMaxLength = 200;

    /// <summary>The subject to show, by the name it is listed under. Null shows every subject.</summary>
    public string? Subject { get; init; }

    /// <summary>The exam term to show, by its public id. Null shows every published term.</summary>
    public Guid? ExamTermId { get; init; }
}

public class GetMyPublishedResultsQueryValidator : AbstractValidator<GetMyPublishedResultsQuery>
{
    public GetMyPublishedResultsQueryValidator()
    {
        RuleFor(q => q.Subject).MaximumLength(GetMyPublishedResultsQuery.SubjectMaxLength).When(q => q.Subject is not null);
    }
}

public class GetMyPublishedResultsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyPublishedResultsQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyTermResultDto>> Handle(GetMyPublishedResultsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var isStudent = await _context.StudentProfiles.AsNoTracking().AnyAsync(p => p.UserDetailsId == personId.Value, cancellationToken);
        if (!isStudent)
        {
            return [];
        }

        var allowedCampusIds = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Exams, AccessRight.View, cancellationToken);

        return await PublishedResultsReader.ReadAsync(
            _context, personId.Value, allowedCampusIds, request.Subject, request.ExamTermId, cancellationToken);
    }
}
