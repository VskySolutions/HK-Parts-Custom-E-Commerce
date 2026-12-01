namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Cached reads of admin-defined system settings (PHP <c>SettingsSystem::getConfig</c>). A store's own
/// row wins; otherwise the "all stores" default is returned. Saves call <see cref="FlushCache"/>.
/// </summary>
public interface ISystemSettingsService
{
    Task<string?> GetAsync(string code, Guid? storeId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, string?>> GetAllAsync(Guid? storeId = null, CancellationToken cancellationToken = default);
    void FlushCache();
}
