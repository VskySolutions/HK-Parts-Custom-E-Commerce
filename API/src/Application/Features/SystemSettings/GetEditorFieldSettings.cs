using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// The system settings the CMS / Layout editors read (PHP <c>SettingsSystem::getConfig('page_*' | 'panels_*' |
/// 'ctas_*')</c> in pages/add, marketingPanels/add and ctas/add): field label overrides, helper text and hide
/// switches. A store's value wins over the "all stores" default. Cached by <see cref="ISystemSettingsService"/>.
/// </summary>
public record GetEditorFieldSettingsQuery(Guid? StoreId = null) : IRequest<IReadOnlyDictionary<string, string?>>;

public class GetEditorFieldSettingsQueryHandler : IRequestHandler<GetEditorFieldSettingsQuery, IReadOnlyDictionary<string, string?>>
{
    private readonly ISystemSettingsService _systemSettings;

    public GetEditorFieldSettingsQueryHandler(ISystemSettingsService systemSettings) => _systemSettings = systemSettings;

    public async Task<IReadOnlyDictionary<string, string?>> Handle(GetEditorFieldSettingsQuery request, CancellationToken cancellationToken)
    {
        var all = await _systemSettings.GetAllAsync(request.StoreId, cancellationToken);
        return all
            .Where(kv => SystemSettingCatalog.EditorPrefixes.Any(p => kv.Key.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                && !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key.ToLowerInvariant(), kv => kv.Value);
    }
}
