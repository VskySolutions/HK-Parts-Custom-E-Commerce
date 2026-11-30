using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>PHP "Test Credentials" for CardPointe: inquireMerchant with one stored row.</summary>
public interface ICardPointeClient
{
    Task<GatewayTestResult> TestCredentialAsync(CardPointeCredential credential, CancellationToken ct);
}
