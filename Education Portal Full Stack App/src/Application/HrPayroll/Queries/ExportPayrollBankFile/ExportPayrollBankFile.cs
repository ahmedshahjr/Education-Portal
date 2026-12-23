using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.ExportPayrollBankFile;

/// <summary>
/// The bank transfer file of an approved payroll run (EDP-59): each staff member's net pay and bank account. The account is
/// decrypted through <see cref="IFieldEncryptor"/>, which audits every unmasking. Needs the HR &amp; Payroll module and the
/// Export right on the run's campus. A draft run, or a staff member without an account, refuses the file.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Export)]
public record ExportPayrollBankFileQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The payroll run's public id.</summary>
    public Guid RunId { get; init; }

    /// <summary>The bank file format. Only the generic format exists today.</summary>
    public PayrollBankFileFormat Format { get; init; } = PayrollBankFileFormat.GlobalDefault;
}

/// <summary>The file content as text, with the billing month for the file name.</summary>
public sealed record PayrollBankFileDto(string Csv, DateOnly BillingMonth);

public class ExportPayrollBankFileQueryValidator : AbstractValidator<ExportPayrollBankFileQuery>
{
    public ExportPayrollBankFileQueryValidator()
    {
        RuleFor(q => q.RunId).NotEmpty();
        RuleFor(q => q.Format).IsInEnum();
    }
}

public class ExportPayrollBankFileQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IFieldEncryptor _encryptor;
    private readonly ICurrentTenant _tenant;

    public ExportPayrollBankFileQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IFieldEncryptor encryptor)
    {
        _campusAccess = campusAccess;
        _context = context;
        _encryptor = encryptor;
        _tenant = tenant;
    }

    public async Task<PayrollBankFileDto> Handle(ExportPayrollBankFileQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var runId = await _context.PayrollRuns.Where(r => r.SchoolId == schoolId).ResolveIdAsync(request.RunId, cancellationToken);
        var run = await _context.PayrollRuns
            .AsNoTracking()
            .Include("_lines")
            .FirstAsync(r => r.Id == runId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(run.CampusId, ModuleCode.HrPayroll, AccessRight.Export, cancellationToken);

        if (run.Status != PayrollRunStatus.Approved)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.RunId), ValidationMessages.BankFileRunNotApproved)]);
        }

        var staffIds = run.Lines.Select(l => l.UserDetailsId).ToList();
        var people = await (
            from profile in _context.StaffProfiles.AsNoTracking()
            join staff in _context.UserDetails.AsNoTracking() on profile.UserDetailsId equals staff.Id
            where staffIds.Contains(profile.UserDetailsId)
            select new { profile.PublicId, profile.UserDetailsId, profile.IbanEncrypted, staff.FirstName, staff.LastName })
            .ToDictionaryAsync(p => p.UserDetailsId, cancellationToken);

        var transfers = new List<PayrollBankTransfer>(run.Lines.Count);
        foreach (var line in run.Lines.OrderBy(l => l.Id))
        {
            if (!people.TryGetValue(line.UserDetailsId, out var person) || person.IbanEncrypted is null)
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                    [new ValidationFailure(nameof(request.RunId), ValidationMessages.BankFileMissingIban)]);
            }

            var iban = await _encryptor.DecryptAsync(person.IbanEncrypted, "StaffProfile", person.PublicId.ToString(), cancellationToken);
            transfers.Add(new PayrollBankTransfer(person.PublicId, $"{person.FirstName} {person.LastName}", iban, line.NetPay));
        }

        return new PayrollBankFileDto(PayrollBankCsv.Build(transfers, run.BillingMonth), run.BillingMonth);
    }
}
