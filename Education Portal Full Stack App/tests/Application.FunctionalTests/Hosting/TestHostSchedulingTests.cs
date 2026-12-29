using EducationPortal.Web.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace EducationPortal.Application.FunctionalTests.Hosting;

/// <summary>No test host runs a job on the clock, so a test's result never depends on when it runs.</summary>
public class TestHostSchedulingTests : TestBase
{
    [Test]
    public async Task ShouldScheduleNoTimedJobThatCanBeTurnedOffInAnyTestHost()
    {
        IServiceProvider[] hosts =
        [
            FunctionalTestSetup.DevelopmentFactory.Services,
            FunctionalTestSetup.ProductionFactory.Services,
            FunctionalTestSetup.SetupScopeFactory.CreateScope().ServiceProvider,
        ];

        foreach (var host in hosts)
        {
            var scheduler = await host.GetRequiredService<ISchedulerFactory>().GetScheduler();

            var jobs = await scheduler.GetJobKeys(GroupMatcher<JobKey>.AnyGroup());

            // The staff clearance check has no setting. It runs once a day and reads no module entitlements.
            jobs.ShouldBeSubsetOf([StaffClearanceAlertJob.Key]);
        }
    }
}
