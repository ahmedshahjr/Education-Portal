using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>A student fee invoice (EDP-41). <see cref="StudentId"/> is the student's person public id.</summary>
public record FeeInvoiceDto(
    Guid Id,
    string Number,
    Guid StudentId,
    Guid CampusId,
    string AcademicYear,
    string BillingPeriod,
    DateOnly DueDate,
    decimal Gross,
    decimal Discount,
    decimal Net,
    decimal LateFine,
    decimal Paid,
    decimal Balance,
    FeeInvoiceStatus Status,
    decimal Tax,
    decimal PreviousArrears,
    string? StudentName = null,
    string? Section = null);
