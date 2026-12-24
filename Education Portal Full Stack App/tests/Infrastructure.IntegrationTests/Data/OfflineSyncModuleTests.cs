using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>The OfflineSync module (EDP-22): a fixed module number and a paid module, not part of every subscription.</summary>
public class OfflineSyncModuleTests
{
    [Test]
    public void ShouldKeepTheModuleNumberFixed()
    {
        ((int)ModuleCode.OfflineSync).ShouldBe(22);
    }

    [Test]
    public void ShouldCatalogOfflineSyncAsAPaidModule()
    {
        var module = ModuleCatalog.CreateModules().Single(m => m.Code == ModuleCode.OfflineSync);

        module.IsCore.ShouldBeFalse();
        module.Name.ShouldBe("Offline sync");
    }
}
