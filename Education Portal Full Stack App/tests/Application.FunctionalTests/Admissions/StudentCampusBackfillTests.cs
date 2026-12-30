using System.Runtime.CompilerServices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>The campus backfill for students enrolled from an enquiry (EDP-8).</summary>
public class StudentCampusBackfillTests : TestBase
{
    [Test]
    public async Task ShouldGiveOnlyStudentsWithoutACampusTheCampusOfTheirEnrolment()
    {
        var (orphanId, assignedId, campusId, otherCampusId) = await SeedAsync();

        await RunBackfillAsync();
        await RunBackfillAsync();

        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await CampusesOfAsync(db, orphanId)).ShouldBe([campusId]);
        (await CampusesOfAsync(db, assignedId)).ShouldBe([otherCampusId]);
    }

    private static Task<List<int>> CampusesOfAsync(ApplicationDbContext db, int personId) =>
        db.UserCampuses.Where(c => c.UserDetailsId == personId).Select(c => c.CampusId).ToListAsync();

    private static async Task<(int Orphan, int Assigned, int Campus, int OtherCampus)> SeedAsync()
    {
        var school = await TestApp.AddSchoolAsync("Backfill Campus", "backfill-campus.localhost");
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await db.Campuses.SingleAsync(c => c.SchoolId == school.Id && c.Kind == CampusKind.Main);
        var other = Campus.Create(school.Id, "Second campus", "0002");
        db.Campuses.Add(other);

        var orphan = UserDetails.Create(school.Id, "Test", null, "Orphan", UserType.Student, null);
        var assigned = UserDetails.Create(school.Id, "Test", null, "Assigned", UserType.Student, null);
        db.UserDetails.AddRange(orphan, assigned);
        var offering = ClassOffering.Create(school.Id, campus.Id, ClassLevel.Class1, "2026-27", 1000, null, "USD", 10, 10, AdmissionStatus.Open, true);
        db.ClassOfferings.Add(offering);
        await db.SaveChangesAsync();

        db.UserCampuses.Add(UserCampus.Create(school.Id, assigned.Id, other.Id));
        db.Enrolments.AddRange(Enrolment.Create(school.Id, orphan.Id, offering.Id), Enrolment.Create(school.Id, assigned.Id, offering.Id));
        await db.SaveChangesAsync();
        return (orphan.Id, assigned.Id, campus.Id, other.Id);
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(StudentCampusFromEnrolmentBackfill.BackfillSql));
    }

    private static IServiceScope MasterScope()
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return scope;
    }
}
