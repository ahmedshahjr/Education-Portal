using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>The period data lock of enquiry work (EDP-6, EDP-28): every entry is dated the day it is made.</summary>
public static class EnquiryPeriod
{
    public static Task EnsureOpenAsync(IApplicationDbContext context, TimeProvider clock, int campusId, CancellationToken cancellationToken) =>
        DataLockRules.EnsureOpenAsync(context, clock, campusId, DataLockSection.AdmissionsEnquiries, DataLockRules.Today(clock), cancellationToken);
}
