using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Communication.Commands.RetryDelivery;
using EducationPortal.Application.Communication.Queries.GetDeliveryLogs;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;
using static EducationPortal.Application.FunctionalTests.Communication.CommunicationTestHelpers;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The delivery log rows that the detail view reads (EDP-48): each row names its campus (or school-wide), and carries the times
/// and the dead-letter reason of its timeline. The detail's manual retry is the retry command: it puts a dead letter back in the
/// queue and clears its dead-letter time, and another school's message is not found.
/// </summary>
public class DeliveryLogDetailTests : TestBase
{
    [Test]
    public async Task ShouldNameTheCampusOfEachMessageAndLeaveItEmptyForASchoolWideMessage()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        var main = await TestApp.MainCampusIdAsync(school.Id);
        var second = await AddCampusAsync(school.Id, "Second", "2002");
        await QueueAsync(school.Id, main, "Main campus notice", "main-1");
        await QueueAsync(school.Id, second, "Second campus notice", "second-1");
        await QueueAsync(school.Id, null, "School-wide notice", "school-1");
        await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var logs = await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery());

        var mainRow = logs.Single(l => l.Subject == "Main campus notice");
        mainRow.CampusName.ShouldBe(Campus.MainName);
        mainRow.CampusId.ShouldBe(await PublicIdAsync(school.Id, main));
        logs.Single(l => l.Subject == "Second campus notice").CampusName.ShouldBe("Second");
        var schoolWide = logs.Single(l => l.Subject == "School-wide notice");
        schoolWide.CampusId.ShouldBeNull();
        schoolWide.CampusName.ShouldBeNull();
    }

    [Test]
    public async Task ShouldReturnTheTimesAndTheDeadLetterReasonOfAFailedMessage()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        await QueueAsync(school.Id, null, "Exam week", "exam-1");
        await DeadLetterAsync(school.Id, "Exam week", "InvalidOperationException");
        await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var row = (await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { Status = OutboxStatus.DeadLetter })).Single();

        row.Subject.ShouldBe("Exam week");
        row.Attempts.ShouldBe(1);
        row.LastError.ShouldBe("InvalidOperationException");
        row.DeadLetteredAt.ShouldNotBeNull();
        row.SentAt.ShouldBeNull();
        row.DeliveredVia.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRetryADeadLetterAndClearItsDeadLetterTime()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        await QueueAsync(school.Id, null, "Exam week", "exam-1");
        await DeadLetterAsync(school.Id, "Exam week", "InvalidOperationException");
        await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await TestApp.SendAsync(new RetryDeliveryCommand { Id = await MessagePublicIdAsync(school.Id, "Exam week") });

        var row = (await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery())).Single();
        row.Status.ShouldBe(OutboxStatus.Queued);
        row.Attempts.ShouldBe(0);
        row.DeadLetteredAt.ShouldBeNull();
        row.LastError.ShouldBeNull();
    }

    [Test]
    public async Task ShouldNotFindOrRetryAnotherSchoolsFailedMessage()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        var other = await SetUpSchoolAsync("School Two", OtherSchoolDomain);
        await QueueAsync(other.Id, null, "Other school notice", "other-1");
        await DeadLetterAsync(other.Id, "Other school notice", "InvalidOperationException");
        var otherMessage = await MessagePublicIdAsync(other.Id, "Other school notice");
        await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        (await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RetryDeliveryCommand { Id = otherMessage }));
    }
}
