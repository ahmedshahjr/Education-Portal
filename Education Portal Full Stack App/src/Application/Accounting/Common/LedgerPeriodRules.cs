using System.Linq.Expressions;
using EducationPortal.Application.Common.Localization;
using FluentValidation;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The period every ledger report needs (EDP-47): both days given, and the end not before the start.</summary>
internal static class LedgerPeriodRules
{
    public static void RequirePeriod<T>(this AbstractValidator<T> validator, Expression<Func<T, DateOnly>> from, Expression<Func<T, DateOnly>> to)
    {
        validator.RuleFor(from).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        validator.RuleFor(to).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        validator.RuleFor(to)
            .GreaterThanOrEqualTo(from)
            .WithMessage(_ => ValidationMessages.StatementPeriodInvalid);
    }
}
