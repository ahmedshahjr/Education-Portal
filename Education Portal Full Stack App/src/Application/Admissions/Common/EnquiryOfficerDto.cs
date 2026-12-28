namespace EducationPortal.Application.Admissions.Common;

/// <summary>A staff member an enquiry can be given to (EDP-28). <see cref="Id"/> is the person's public id.</summary>
public record EnquiryOfficerDto(Guid Id, string Name);
