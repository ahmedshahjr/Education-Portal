using EducationPortal.Domain.Entities;
using EducationPortal.Domain.ValueObjects;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The admission enquiry table (EDP-28, T-006.1): the length limits of a parent's and a child's details, the indexes the
/// school's inbox reads by, and the database rule that an online enquiry records consent. The tenant isolation and the
/// use cases are covered by the functional tests.
/// </summary>
public class AdmissionEnquiryConfigurationTests
{
    [Test]
    public void ShouldLimitTheNamesPhoneAndMessageAsTheDomainDoes()
    {
        var entity = MapEnquiry();

        entity.FindProperty(nameof(AdmissionEnquiry.ChildName))!.GetMaxLength().ShouldBe(AdmissionEnquiry.NameMaxLength);
        entity.FindProperty(nameof(AdmissionEnquiry.ParentName))!.GetMaxLength().ShouldBe(AdmissionEnquiry.NameMaxLength);
        entity.FindProperty(nameof(AdmissionEnquiry.Phone))!.GetMaxLength().ShouldBe(ContactRules.PhoneMaxLength);
        entity.FindProperty(nameof(AdmissionEnquiry.Message))!.GetMaxLength().ShouldBe(AdmissionEnquiry.MessageMaxLength);
    }

    [Test]
    public void ShouldIndexTheInboxBySchoolStatusAndSubmissionTime()
    {
        var entity = MapEnquiry();

        var expected = new[] { nameof(AdmissionEnquiry.SchoolId), nameof(AdmissionEnquiry.Status), nameof(AdmissionEnquiry.SubmittedAt) };
        entity.GetIndexes().ShouldContain(i => i.Properties.Select(p => p.Name).SequenceEqual(expected));
    }

    [Test]
    public void ShouldRequireConsentOnAnOnlineEnquiryInTheDatabase()
    {
        var entity = MapEnquiry();

        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_AdmissionEnquiries_OnlineNeedsConsent");
    }

    [Test]
    public void ShouldLinkAnAdmittedEnquiryToItsStudentAndCountItsChanges()
    {
        var entity = MapEnquiry();

        entity.FindProperty(nameof(AdmissionEnquiry.EnrolledUserDetailsId))!.IsNullable.ShouldBeTrue();
        entity.GetForeignKeys().ShouldContain(fk => fk.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(AdmissionEnquiry.EnrolledUserDetailsId) }));
        entity.FindProperty(nameof(AdmissionEnquiry.Version))!.IsConcurrencyToken.ShouldBeTrue();
    }

    private static IMutableEntityType MapEnquiry()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AdmissionEnquiryConfiguration());
        return builder.Model.FindEntityType(typeof(AdmissionEnquiry))!;
    }
}
