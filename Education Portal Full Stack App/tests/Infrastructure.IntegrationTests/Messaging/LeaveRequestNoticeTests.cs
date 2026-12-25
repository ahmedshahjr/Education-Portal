using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Messaging;

/// <summary>
/// The leave-request notice to the campus principal and the homeroom teachers (EDP-65). The text is read from the resources in each
/// school language (en, ar, ur) and names no child, parent or reason. The outbox row it produces must fit the outbox's source key
/// and keep the notice in-app for the recipient's account.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class LeaveRequestNoticeTests
{
    [TestCase("en")]
    [TestCase("ar")]
    [TestCase("ur")]
    public void ShouldRenderANonEmptyNoticeInEachSchoolLanguage(string languageCode)
    {
        var (subject, body) = LeaveRequestReceivedMessage.Render(languageCode);

        subject.ShouldNotBeNullOrWhiteSpace();
        body.ShouldNotBeNullOrWhiteSpace();
        subject.Length.ShouldBeLessThanOrEqualTo(SchoolEvent.TitleMaxLength);
    }

    [Test]
    public void ShouldRenderTheEnglishNoticeWithoutNamingAChildOrTheReason()
    {
        var (subject, body) = LeaveRequestReceivedMessage.Render("en");

        subject.ShouldBe("A leave request is waiting for review");
        body.ShouldContain("leave request");
        body.ShouldNotContain("{");
    }

    [Test]
    public void ShouldFallBackToEnglishWhenTheSchoolHasNoCountryLanguage()
    {
        var fallback = LeaveRequestReceivedMessage.Render(null);
        var english = LeaveRequestReceivedMessage.Render("en");

        fallback.ShouldBe(english);
    }

    [Test]
    public void ShouldQueueAnInAppOutboxRowWhoseSourceKeyFitsTheOutbox()
    {
        var sourceKey = $"leave:{Guid.NewGuid():N}:{int.MaxValue}";
        var (subject, body) = LeaveRequestReceivedMessage.Render("en");

        var message = OutboxMessage.Queue(
            schoolId: 1,
            recipientAccountId: "principal-account",
            channel: OutboxChannel.InApp,
            subject: subject,
            body: body,
            sourceKey: sourceKey,
            queuedAt: DateTimeOffset.UtcNow,
            audience: null,
            campusId: 2);

        message.Channel.ShouldBe(OutboxChannel.InApp);
        message.SourceKey.ShouldBe(sourceKey);
        message.CampusId.ShouldBe(2);
        message.RecipientAccountId.ShouldBe("principal-account");
    }
}
