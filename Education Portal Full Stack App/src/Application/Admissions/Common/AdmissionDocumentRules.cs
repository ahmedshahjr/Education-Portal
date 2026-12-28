using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>
/// The admission document rule (EDP-29): the school's checklist against the documents an enquiry has received. A missing
/// critical document refuses the enrolment; a missing non-critical one makes the child provisional.
/// </summary>
public static class AdmissionDocumentRules
{
    /// <summary>The checklist documents the enquiry does not have yet, in the checklist's order.</summary>
    public static IReadOnlyList<SchoolDocument> MissingFrom(IReadOnlyCollection<SchoolDocument> checklist, IReadOnlySet<int> receivedDocumentIds) =>
        checklist.Where(d => !receivedDocumentIds.Contains(d.Id)).ToList();
}
