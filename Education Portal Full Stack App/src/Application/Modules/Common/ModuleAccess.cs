using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.Modules.Common;

/// <inheritdoc cref="IModuleAccess"/>
public class ModuleAccess : IModuleAccess
{
    private readonly IApplicationDbContext _context;
    private readonly IModuleEntitlementStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly ITenantSystemScope _systemScope;

    public ModuleAccess(IApplicationDbContext context, IModuleEntitlementStore store, TimeProvider timeProvider, ITenantSystemScope systemScope)
    {
        _context = context;
        _store = store;
        _timeProvider = timeProvider;
        _systemScope = systemScope;
    }

    public async Task<bool> HasModuleAsync(int schoolId, ModuleCode moduleCode, int? campusId, CancellationToken cancellationToken)
    {
        var entitlements = await GetAsync(schoolId, cancellationToken);
        return entitlements.Has(moduleCode, campusId, _timeProvider.GetUtcNow());
    }

    public async Task<IReadOnlyList<ModuleCode>> GetEnabledCodesAsync(int schoolId, CancellationToken cancellationToken)
    {
        var entitlements = await GetAsync(schoolId, cancellationToken);
        return entitlements.EnabledCodes(_timeProvider.GetUtcNow());
    }

    private Task<ModuleEntitlements> GetAsync(int schoolId, CancellationToken cancellationToken) =>
        _store.GetAsync(schoolId, ct => ModuleEntitlementLoader.LoadAsync(_context, _systemScope, schoolId, ct), cancellationToken);
}
