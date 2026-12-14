using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Tenancy;

/// <summary>
/// The application connects to PostgreSQL as the restricted runtime role, not as the owner (SEC-CFG-04, ADR-026). These tests
/// go through the application's own <see cref="ApplicationDbContext"/>, so they check the connection the requests really use.
/// </summary>
public class RuntimeDatabaseRoleTests : TestBase
{
    [Test]
    public async Task ShouldConnectTheApplicationAsARoleThatIsNotASuperuserAndDoesNotBypassRowLevelSecurity()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database;

        await database.OpenConnectionAsync();
        try
        {
            await using var command = database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT current_user, rolsuper, rolbypassrls, rolcreatedb, rolcreaterole FROM pg_roles WHERE rolname = current_user";
            await using var reader = await command.ExecuteReaderAsync();
            (await reader.ReadAsync()).ShouldBeTrue();

            reader.GetString(0).ShouldBe(DatabaseConnections.RuntimeRole);
            reader.GetBoolean(1).ShouldBeFalse("the runtime role must not be a superuser");
            reader.GetBoolean(2).ShouldBeFalse("the runtime role must not bypass row-level security");
            reader.GetBoolean(3).ShouldBeFalse("the runtime role must not create databases");
            reader.GetBoolean(4).ShouldBeFalse("the runtime role must not create roles");
        }
        finally
        {
            await database.CloseConnectionAsync();
        }
    }

    [Test]
    public async Task ShouldRefuseTheRuntimeRoleToChangeTheSchema()
    {
        await using var connection = new NpgsqlConnection(FunctionalTestSetup.RuntimeConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("CREATE TABLE schools.runtime_role_probe (\"Id\" integer)", connection);
        var error = await Should.ThrowAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

        error.SqlState.ShouldBe("42501");
    }

    [Test]
    public async Task ShouldRefuseTheRuntimeRoleToChangeTheSecurityAuditLog()
    {
        await using var connection = new NpgsqlConnection(FunctionalTestSetup.RuntimeConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("DELETE FROM audit.\"SecurityAuditEvents\"", connection);
        var error = await Should.ThrowAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

        error.SqlState.ShouldBe("42501");
    }

    [Test]
    public async Task ShouldShowAnotherSchoolsRowsToTheRuntimeRoleOnlyThroughARowLevelSecurityBypass()
    {
        var one = await TestApp.AddSchoolAsync("Runtime Role School One", "runtime-role-one.localhost");
        var two = await TestApp.AddSchoolAsync("Runtime Role School Two", "runtime-role-two.localhost");

        using (var master = FunctionalTestSetup.ScopeFactory.CreateScope())
        {
            TestApp.SetTenant(master.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
            (await master.ServiceProvider.GetRequiredService<ApplicationDbContext>().Campuses
                // compliance-exception: SEC-AUTHZ-03 the test removes the EF filters on purpose, to prove the database (row-level security) hides other schools' rows
                .IgnoreQueryFilters()
                .CountAsync(c => c.SchoolId == two.Id)).ShouldBeGreaterThan(0);
        }

        // A school's request ignores the query filters on purpose: the database must still hide the other school's rows.
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(one.Id));
        var foreign = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Campuses
            // compliance-exception: SEC-AUTHZ-03 the test removes the EF filters on purpose, to prove the database (row-level security) hides other schools' rows
            .IgnoreQueryFilters()
            .Where(c => c.SchoolId != one.Id)
            .ToListAsync();

        foreign.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldFollowTheTenantOfTheRequestWhenItChangesOnTheSameOpenConnection()
    {
        var school = await TestApp.AddSchoolAsync("Runtime Switch School", "runtime-switch-school.localhost");

        // A sign-in on the master domain for a school without a domain acts as that school on the same request (ADR-020).
        // The connection is already open as the master tenant, so the database must read with the school's tenant afterwards.
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var current = scope.ServiceProvider.GetRequiredService<CurrentTenant>();
        current.Set(TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        await context.Database.OpenConnectionAsync();

        // compliance-exception: SEC-AUTHZ-03 the test reads the schools with the filters removed, to prove the database follows the tenant of the connection
        var asMaster = await context.Campuses.IgnoreQueryFilters().Select(c => c.SchoolId).Distinct().ToListAsync();
        asMaster.ShouldNotContain(school.Id);

        current.ActAsSchoolWithoutDomain(TestApp.Resolve(school.Id));

        // compliance-exception: SEC-AUTHZ-03 the test reads the schools with the filters removed, to prove the database follows the tenant of the connection
        var asSchool = await context.Campuses.IgnoreQueryFilters().Select(c => c.SchoolId).Distinct().ToListAsync();
        asSchool.ShouldContain(school.Id);
        asSchool.ShouldNotContain(TestApp.MasterSchoolId);
    }
}
