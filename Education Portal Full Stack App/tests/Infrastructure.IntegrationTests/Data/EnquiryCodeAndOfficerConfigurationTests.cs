using EducationPortal.Domain.Entities;
using EducationPortal.Domain.ValueObjects;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The enquiry columns added in EDP-28: the reference code is unique per school and at most 13 characters, the date of birth
/// is nullable in the database (rows saved before it was collected are not back-filled; the create use cases require it), and
/// a follow-up can carry a scheduled time. The behaviour is covered by the functional tests.
/// </summary>
public class EnquiryCodeAndOfficerConfigurationTests
{
    [Test]
    public void ShouldKeepTheEnquiryCodeUniquePerSchool()
    {
        var entity = MapEnquiry();

        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
            nameof(AdmissionEnquiry.SchoolId),
            nameof(AdmissionEnquiry.Code),
        ]));
        index.IsUnique.ShouldBeTrue();
        entity.FindProperty(nameof(AdmissionEnquiry.Code))!.IsNullable.ShouldBeFalse();
        entity.FindProperty(nameof(AdmissionEnquiry.Code))!.GetMaxLength().ShouldBe(EnquiryCode.Length);
    }

    [Test]
    public void ShouldStoreTheDateOfBirthAsANullableDate()
    {
        var property = MapEnquiry().FindProperty(nameof(AdmissionEnquiry.DateOfBirth))!;

        property.IsNullable.ShouldBeTrue();
        property.ClrType.ShouldBe(typeof(DateOnly?));
    }

    [Test]
    public void ShouldStoreTheScheduledTimeOfAFollowUpAndIndexItByEnquiry()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new EnquiryFollowUpConfiguration());
        var entity = builder.Model.FindEntityType(typeof(EnquiryFollowUp))!;

        entity.FindProperty(nameof(EnquiryFollowUp.ScheduledFor))!.IsNullable.ShouldBeTrue();
        var expected = new[] { nameof(EnquiryFollowUp.EnquiryId), nameof(EnquiryFollowUp.ScheduledFor) };
        entity.GetIndexes().ShouldContain(i => i.Properties.Select(p => p.Name).SequenceEqual(expected));
    }

    private static Microsoft.EntityFrameworkCore.Metadata.IMutableEntityType MapEnquiry()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AdmissionEnquiryConfiguration());
        return builder.Model.FindEntityType(typeof(AdmissionEnquiry))!;
    }
}
