using System.Globalization;
using System.Reflection;
using System.Resources;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Localization;

/// <summary>
/// Every validation message has text in English, Arabic and Urdu (ADR-005). A message with no resource entry reads as null, and
/// the API then answers with an empty error (EDP-40).
/// </summary>
public class ValidationMessagesResourceTests
{
    private const string TypeName = "EducationPortal.Application.Common.Localization.ValidationMessages";

    [TestCase("")]
    [TestCase("ar")]
    [TestCase("ur")]
    public void ShouldHaveATextForEveryMessage(string culture)
    {
        var type = typeof(Application.Common.Security.AuthorizeAttribute).Assembly.GetType(TypeName, throwOnError: true)!;
        var manager = (ResourceManager)type.GetProperty("ResourceManager", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var resources = manager.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false).ShouldNotBeNull();

        var missing = type.GetProperties(BindingFlags.Static | BindingFlags.NonPublic)
            .Where(p => p.PropertyType == typeof(string) && string.IsNullOrWhiteSpace(resources.GetString(p.Name)))
            .Select(p => p.Name)
            .ToList();

        missing.ShouldBeEmpty();
    }
}
