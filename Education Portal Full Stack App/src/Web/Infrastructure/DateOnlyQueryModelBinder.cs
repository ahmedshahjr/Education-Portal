using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EducationPortal.Web.Infrastructure;

/// <summary>
/// Binds a day from a query string or route. The generated client sends days as ISO date-times (for example
/// 2026-12-24T00:00:00.000Z), which the built-in binder refuses, so the UTC day of a date-time is taken.
/// </summary>
public sealed class DateOnlyQueryModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (string.IsNullOrEmpty(value))
        {
            return Task.CompletedTask;
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            bindingContext.Result = ModelBindingResult.Success(day);
        }
        else if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var moment))
        {
            bindingContext.Result = ModelBindingResult.Success(DateOnly.FromDateTime(moment.UtcDateTime));
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "The value is not a date.");
        }

        return Task.CompletedTask;
    }
}

/// <summary>Uses <see cref="DateOnlyQueryModelBinder"/> for every <see cref="DateOnly"/> outside a request body.</summary>
public sealed class DateOnlyQueryModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        (Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType) == typeof(DateOnly)
            ? new DateOnlyQueryModelBinder()
            : null;
}
