namespace HKPartsEcommerce.Application.Common.Exceptions;

/// <summary>The payment gateway refused (or could not run) a refund; no money was recorded as returned. HTTP 409.</summary>
public class RefundFailedException : ConflictException
{
    public RefundFailedException(string gatewayName, decimal amount, string currencyCode, string reason)
        : base($"We are sorry, but your refund attempt to {gatewayName} has failed: {reason.TrimEnd('.', ' ')}. " +
               $"You must manually refund the customer {currencyCode} {amount:0.00} at the gateway level, then record it as a manual refund.")
        => Reason = reason;

    /// <summary>The gateway's own message.</summary>
    public string Reason { get; }
}
