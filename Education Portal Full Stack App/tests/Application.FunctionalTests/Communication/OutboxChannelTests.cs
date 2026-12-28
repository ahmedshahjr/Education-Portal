using EducationPortal.Application.Communication.Outbox.DispatchOutbox;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The WhatsApp and SMS channels of the outbox (T-011.2). WhatsApp fails over to SMS when it is throttled or fails on its last
/// attempt. An SMS that cannot be sent falls back to the recipient's inbox. Every fallback is recorded as the channel that
/// carried the message, and a person with no phone number is dead-lettered, not sent elsewhere without an address.
/// </summary>
public class OutboxChannelTests : TestBase
{
    private const string Domain = "outbox-channels.localhost";
    private const string Phone = "+15555550100";

    [SetUp]
    public void ResetChannels() => MessagingChannelFake.Reset();

    [Test]
    public async Task ShouldSendByWhatsAppWhenItIsAvailable()
    {
        var school = await TestApp.AddSchoolAsync("Channels School", Domain);
        var account = await CreateParentAsync(school.Id, "Sana", Phone, "sana@" + Domain);
        await QueueAsync(school.Id, account, OutboxChannel.WhatsApp, "whatsapp-ok");

        await RunAtAsync(1);

        var message = await ReadAsync("whatsapp-ok");
        message.Status.ShouldBe(OutboxStatus.Sent);
        message.DeliveredVia.ShouldBe(OutboxChannel.WhatsApp);
    }

    [Test]
    public async Task ShouldFailOverToSmsAtOnceWhenWhatsAppIsThrottled()
    {
        var school = await TestApp.AddSchoolAsync("Throttle School", Domain);
        var account = await CreateParentAsync(school.Id, "Hira", Phone, "hira@" + Domain);
        await QueueAsync(school.Id, account, OutboxChannel.WhatsApp, "whatsapp-throttled");
        MessagingChannelFake.WhatsApp = MessagingChannelFake.Outcome.Throttled;

        await RunAtAsync(1);

        var message = await ReadAsync("whatsapp-throttled");
        message.Status.ShouldBe(OutboxStatus.Sent);
        message.DeliveredVia.ShouldBe(OutboxChannel.Sms);
        message.Attempts.ShouldBe(0);
    }

    [Test]
    public async Task ShouldFallBackToTheInboxWhenSmsFailsAfterWhatsAppIsThrottled()
    {
        var school = await TestApp.AddSchoolAsync("Inbox School", Domain);
        var account = await CreateParentAsync(school.Id, "Zara", Phone, "zara@" + Domain);
        await QueueAsync(school.Id, account, OutboxChannel.WhatsApp, "whatsapp-to-inbox");
        MessagingChannelFake.WhatsApp = MessagingChannelFake.Outcome.Throttled;
        MessagingChannelFake.Sms = MessagingChannelFake.Outcome.Fails;

        await RunAtAsync(1);

        var message = await ReadAsync("whatsapp-to-inbox");
        message.Status.ShouldBe(OutboxStatus.Sent);
        message.DeliveredVia.ShouldBe(OutboxChannel.InApp);
        (await CountInboxAsync(account, "whatsapp-to-inbox")).ShouldBe(1);
    }

    [Test]
    public async Task ShouldRetryAFailedWhatsAppSendWithBackoffAndFailOverToSmsOnTheLastAttempt()
    {
        var school = await TestApp.AddSchoolAsync("Retry School", Domain);
        var account = await CreateParentAsync(school.Id, "Mariam", Phone, "mariam@" + Domain);
        await QueueAsync(school.Id, account, OutboxChannel.WhatsApp, "whatsapp-retries");
        MessagingChannelFake.WhatsApp = MessagingChannelFake.Outcome.Fails;

        // The first two failures are retried with backoff; nothing is sent by SMS yet.
        await RunAtAsync(1);
        var afterFirst = await ReadAsync("whatsapp-retries");
        afterFirst.Status.ShouldBe(OutboxStatus.Retrying);
        afterFirst.Attempts.ShouldBe(1);
        afterFirst.DeliveredVia.ShouldBeNull();
        afterFirst.LastError.ShouldBe(nameof(HttpRequestException));

        await RunAtAsync(10);
        (await ReadAsync("whatsapp-retries")).Attempts.ShouldBe(2);

        // The last allowed WhatsApp attempt fails, so the message goes to SMS in the same run.
        await RunAtAsync(30);
        var message = await ReadAsync("whatsapp-retries");
        message.Status.ShouldBe(OutboxStatus.Sent);
        message.DeliveredVia.ShouldBe(OutboxChannel.Sms);
    }

    [Test]
    public async Task ShouldDeadLetterAWhatsAppMessageToAPersonWithNoPhoneNumber()
    {
        var school = await TestApp.AddSchoolAsync("No Phone School", Domain);
        var account = await CreateParentAsync(school.Id, "Noor", null, "noor@" + Domain);
        await QueueAsync(school.Id, account, OutboxChannel.WhatsApp, "whatsapp-no-phone");

        await RunAtAsync(1);

        var message = await ReadAsync("whatsapp-no-phone");
        message.Status.ShouldBe(OutboxStatus.DeadLetter);
        message.LastError.ShouldBe(DispatchOutboxCommandHandler.NoPhoneError);
        message.DeliveredVia.ShouldBeNull();
    }

    private static Task RunAtAsync(int minutesAfterQueue) =>
        OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, QueuedAt.AddMinutes(minutesAfterQueue), CancellationToken.None);

    private static readonly DateTimeOffset QueuedAt = DateTimeOffset.UtcNow.AddMinutes(-1);

    private static async Task<string> CreateParentAsync(int schoolId, string firstName, string? phone, string email)
    {
        TestApp.UseTenant(schoolId);
        var person = UserDetails.Create(schoolId, firstName, null, "Parent", UserType.Parent, phone);
        await TestApp.AddAsync(person);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person.PublicId).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }

    private static async Task QueueAsync(int schoolId, string account, OutboxChannel channel, string sourceKey)
    {
        TestApp.UseTenant(schoolId);
        await TestApp.AddAsync(OutboxMessage.Queue(schoolId, account, channel, "Attendance alert", "Your child was absent today.", sourceKey, QueuedAt));
    }

    private static async Task<OutboxMessage> ReadAsync(string sourceKey)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages.SingleAsync(m => m.SourceKey == sourceKey);
    }

    private static async Task<int> CountInboxAsync(string accountId, string sourceKey)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Notifications.CountAsync(n => n.RecipientAccountId == accountId && n.SourceKey == sourceKey);
    }
}
