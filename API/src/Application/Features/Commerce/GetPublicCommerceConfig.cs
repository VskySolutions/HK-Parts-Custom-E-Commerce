using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Settings;

namespace HKPartsEcommerce.Application.Features.Commerce;

/// <summary>
/// Public commerce config for the storefront (REQ-INQ-001). The /shop area loads this once and branches
/// the whole buying flow off it, so an inquiry-only tenant never renders a payment step.
/// </summary>
public record GetPublicCommerceConfigQuery : IRequest<PublicCommerceConfigDto>;

public class GetPublicCommerceConfigQueryHandler
    : IRequestHandler<GetPublicCommerceConfigQuery, PublicCommerceConfigDto>
{
    private readonly ICommerceModeService _commerce;
    private readonly ISettingsService _settings;

    public GetPublicCommerceConfigQueryHandler(ICommerceModeService commerce, ISettingsService settings)
    {
        _commerce = commerce;
        _settings = settings;
    }

    public async Task<PublicCommerceConfigDto> Handle(
        GetPublicCommerceConfigQuery request, CancellationToken cancellationToken)
    {
        var dto = PublicCommerceConfigDto.From(await _commerce.GetAsync(cancellationToken));
        dto.UseInventory = await CatalogSettingsReader.GetBoolAsync(_settings, CatalogSettingKeys.UseInventory, true, cancellationToken);
        dto.AllowBackorders = await CatalogSettingsReader.GetBoolAsync(_settings, CatalogSettingKeys.AllowBackorders, false, cancellationToken);
        dto.ShowYouMayAlsoLike = await CatalogSettingsReader.GetBoolAsync(_settings, CatalogSettingKeys.ShowYouMayAlsoLike, true, cancellationToken);
        return dto;
    }
}
