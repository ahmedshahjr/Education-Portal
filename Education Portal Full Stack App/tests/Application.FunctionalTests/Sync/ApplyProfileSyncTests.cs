using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Sync.Commands.ApplyProfileSync;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Sync;

[TestFixture]
public class ApplyProfileSyncTests : TestBase
{
    [Test]
    public async Task ShouldApplyAnOfflineEditNewerThanTheServersLastChange()
    {
        var (school, campus, person) = await SetUpAsync("Profile Newer", "profile-newer.localhost", onCampus: true);

        var result = await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, Edit(person, "Amal", "Noor", DateTimeOffset.UtcNow)));

        result.Results.Single().Outcome.ShouldBe(SyncOutcome.Applied);
        (await PersonAsync(school, person)).FirstName.ShouldBe("Amal");
        var audit = await AuditAsync(school);
        var lines = audit.Split('\n');
        lines.Single(line => line.Contains("\"outcome\"")).ShouldContain("\"outcome\": \"Applied\"");
    }

    [Test]
    public async Task ShouldRefuseAnOfflineEditOlderThanTheServersLastChange()
    {
        var (school, campus, person) = await SetUpAsync("Profile Older", "profile-older.localhost", onCampus: true);
        await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, Edit(person, "Amal", "Noor", DateTimeOffset.UtcNow)));

        var result = await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, Edit(person, "Old", "Name", DateTimeOffset.UtcNow.AddMinutes(-10))));

        var refused = result.Results.Single();
        refused.Outcome.ShouldBe(SyncOutcome.Rejected);
        refused.RejectionCode.ShouldBe(ApplyProfileSyncCommandHandler.ServerVersionNewerCode);
        (await PersonAsync(school, person)).FirstName.ShouldBe("Amal");
    }

    [Test]
    public async Task ShouldIgnoreAReplayOfAnAppliedEdit()
    {
        var (school, campus, person) = await SetUpAsync("Profile Replay", "profile-replay.localhost", onCampus: true);
        var edit = Edit(person, "Amal", "Noor", DateTimeOffset.UtcNow);
        await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, edit));

        var replay = await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, edit));

        replay.Results.Single().RejectionCode.ShouldBe(ApplyProfileSyncCommandHandler.ServerVersionNewerCode);
        (await PersonAsync(school, person)).FirstName.ShouldBe("Amal");
    }

    [Test]
    public async Task ShouldKeepTheLaterOfTwoEditsInOneBatch()
    {
        var (school, campus, person) = await SetUpAsync("Profile Two", "profile-two.localhost", onCampus: true);
        var now = DateTimeOffset.UtcNow;

        var result = await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(
            campus,
            Edit(person, "Second", "Name", now.AddMilliseconds(2)),
            Edit(person, "First", "Name", now.AddMilliseconds(1))));

        result.Results.Count(r => r.Outcome == SyncOutcome.Applied).ShouldBe(2);
        (await PersonAsync(school, person)).FirstName.ShouldBe("Second");
    }

    [Test]
    public async Task ShouldRefuseAPersonOfAnotherSchool()
    {
        var (mine, campus, _) = await SetUpAsync("Profile Mine", "profile-mine.localhost", onCampus: true);
        var (_, _, theirs) = await SetUpAsync("Profile Theirs", "profile-theirs.localhost", onCampus: true);
        TestApp.UseTenant(mine.Id);

        var result = await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, Edit(theirs, "Amal", "Noor", DateTimeOffset.UtcNow)));

        result.Results.Single().RejectionCode.ShouldBe(ApplyProfileSyncCommandHandler.PersonNotFoundCode);
    }

    [Test]
    public async Task ShouldRefuseAPersonWhoIsNotOnTheCampus()
    {
        var (school, campus, person) = await SetUpAsync("Profile Off Campus", "profile-off-campus.localhost", onCampus: false);

        var result = await TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, Edit(person, "Amal", "Noor", DateTimeOffset.UtcNow)));

        result.Results.Single().RejectionCode.ShouldBe(ApplyProfileSyncCommandHandler.NotOnCampusCode);
        (await PersonAsync(school, person)).FirstName.ShouldBe("Ali");
    }

    [Test]
    public async Task ShouldRefuseTheEditForAUserWithoutTheStaffEditRight()
    {
        // Staff is a core module, so no school can switch it off; the right is what refuses here.
        var (school, campus, person) = await SetUpAsync("Profile No Right", "profile-no-right.localhost", onCampus: true);
        await TestApp.RunAsUserAsync(school.Id, "clerk@profile-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<ApplyProfileSyncResult>(Batch(campus, Edit(person, "Amal", "Noor", DateTimeOffset.UtcNow))));
    }

    private static async Task<(EntityIds School, Guid Campus, Guid Person)> SetUpAsync(string name, string domain, bool onCampus)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Staff, ModuleCode.Campus]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var person = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Ali", LastName = "Khan", UserType = UserType.Student });

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.Where(c => c.SchoolId == school.Id).OrderBy(c => c.Id).FirstAsync();
        if (onCampus)
        {
            var details = await context.UserDetails.SingleAsync(p => p.PublicId == person);
            context.UserCampuses.Add(UserCampus.Create(school.Id, details.Id, campus.Id));
            await context.SaveChangesAsync();
        }

        return (school, campus.PublicId, person);
    }

    private static ApplyProfileSyncCommand Batch(Guid campus, params SyncProfileOperation[] operations) =>
        new() { BatchId = Guid.NewGuid(), CampusId = campus, Operations = operations };

    private static SyncProfileOperation Edit(Guid person, string firstName, string lastName, DateTimeOffset changedAt) =>
        new()
        {
            ClientOperationId = Guid.NewGuid(),
            UserDetailsId = person,
            ChangedAt = changedAt,
            FirstName = firstName,
            LastName = lastName,
        };

    private static async Task<UserDetails> PersonAsync(EntityIds school, Guid person)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.AsNoTracking().SingleAsync(p => p.PublicId == person);
    }

    private static async Task<string> AuditAsync(EntityIds school)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var rows = await context.ChangeAuditEntries.AsNoTracking().Where(a => a.SchoolId == school.Id && a.EntityType == nameof(UserDetails)).ToListAsync();
        return string.Join("\n", rows.Select(r => r.Changes));
    }
}
