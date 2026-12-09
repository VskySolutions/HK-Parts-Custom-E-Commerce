using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Infrastructure.Payments.Adapters;

/// <summary>
/// Purchase order (PHP "po"): no gateway. The buyer's PO number is required and the order awaits payment until staff
/// mark it paid (capture).
/// </summary>
public class PurchaseOrderGatewayAdapter : ManualPaymentAdapterBase, IPaymentGatewayAdapter
{
    public override PaymentMethodType Method => PaymentMethodType.PurchaseOrder;
    protected override string ReferencePrefix => "PO";

    Task<PaymentResult> IPaymentGatewayAdapter.AuthorizeAsync(PaymentRequest req, CaptureMode mode, CancellationToken ct)
        => string.IsNullOrWhiteSpace(req.Customer?.PoNumber)
            ? Task.FromResult(PaymentResult.Failed("Please enter your PO number."))
            : AuthorizeAsync(req, mode, ct);
}

/// <summary>Shared plumbing of the gateways whose settings live on a <see cref="PaymentMethodCredentialBase"/> row.</summary>
public abstract class PaymentMethodAdapterBase<TRow> : PaymentGatewayAdapterBase where TRow : PaymentMethodCredentialBase
{
    protected const string BuyerDeclined = "We are sorry, but your credit card payment has failed.";

    protected readonly IApplicationDbContext Db;

    protected PaymentMethodAdapterBase(ICredentialVault vault, IHttpClientFactory http, IApplicationDbContext db, ILogger logger)
        : base(vault, http, logger) => Db = db;

    protected async Task<TRow> RowAsync(CancellationToken ct)
        => await PaymentMethodCredentials.ActiveAsync(Db, Method, ct) is TRow { IsConfigured: true } row
            ? row
            : throw new InvalidOperationException($"{Method} is not configured (Integrations → {Method}).");

    protected static bool AuthOnly(TRow row) => string.Equals(row.TransactionType, "AuthOnly", StringComparison.OrdinalIgnoreCase);

    protected async Task<PaymentResult?> GuardNullable(string operation, Func<Task<PaymentResult>> action) => await GuardAsync(operation, action);

    /// <summary>Sends a request and returns the status with the parsed JSON ({} when the body is not JSON).</summary>
    protected async Task<(HttpStatusCode Status, JsonElement Root)> JsonAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using (request)
        using (var response = await CreateClient().SendAsync(request, ct))
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            try
            {
                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
                return (response.StatusCode, doc.RootElement.Clone());
            }
            catch (JsonException)
            {
                using var empty = JsonDocument.Parse("{}");
                return (response.StatusCode, empty.RootElement.Clone());
            }
        }
    }

    protected static HttpRequestMessage Request(HttpMethod method, string url, object? body = null)
    {
        var r = new HttpRequestMessage(method, url);
        if (body is not null)
            r.Content = new StringContent(JsonSerializer.Serialize(body, body.GetType()), Encoding.UTF8, "application/json");
        return r;
    }

    protected static HttpRequestMessage Basic(HttpRequestMessage r, string user, string password)
    {
        r.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
        return r;
    }

    protected static bool Ok(HttpStatusCode s) => (int)s is >= 200 and < 300;

    /// <summary>A property as text, whether the gateway sent a string or a number.</summary>
    protected static string? Text(JsonElement e, string name)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Number => v.GetRawText(),
                _ => null,
            }
            : null;

    protected static string Money(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    protected static string? Last4(string? value) => value is { Length: >= 4 } ? value[^4..] : null;

    protected static PaymentResult Voided(string id)
        => new(true, PaymentStatus.Voided, TransactionId: id, GatewayReference: id)
        {
            Details = new PaymentGatewayDetails { PerformedAs = PaymentTransactionType.Void, RefTransactionId = id },
        };

    protected static PaymentResult Refunded(string? refundId, string originalId, decimal amount)
        => new(true, PaymentStatus.Refunded, TransactionId: refundId ?? originalId, GatewayReference: refundId ?? originalId, CapturedAmount: amount)
        {
            Details = new PaymentGatewayDetails { RefTransactionId = originalId },
        };

    protected static string TransactionOf(PaymentRecord p)
        => p.TransactionId ?? p.AuthorizationId ?? throw new InvalidOperationException("the payment has no gateway transaction id.");
}

/// <summary>
/// CardPointe (CardConnect) REST: auth / capture / refund / void / inquire. The card is tokenized by CardPointe's hosted
/// iframe, so only the token reaches the store. "Delayed" holds the full amount (the PHP site held $1 and re-charged the
/// stored card), so the capture is guaranteed while the hold lasts.
/// </summary>
public class CardPointeGatewayAdapter : PaymentMethodAdapterBase<CardPointeCredential>, IPaymentGatewayAdapter, ICardPointeClient
{
    private static readonly Dictionary<string, string> CardTypes = new()
    {
        ["A"] = "Amex", ["D"] = "Discover", ["M"] = "Mastercard", ["V"] = "Visa",
    };

    public CardPointeGatewayAdapter(ICredentialVault vault, IHttpClientFactory http, IApplicationDbContext db, ILogger<CardPointeGatewayAdapter> logger)
        : base(vault, http, db, logger) { }

    public override PaymentMethodType Method => PaymentMethodType.CardPointe;

    private async Task<(HttpStatusCode Status, JsonElement Root)> CallAsync(
        CardPointeCredential row, HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var r = await JsonAsync(Basic(Request(method, $"{row.Host}/cardconnect/rest/{path}", body), row.ApiUsername!, row.ApiPassword!), ct);
        if (row.LoggingEnabled)
            // Codes and ids only: never the request (card token, password).
            Logger.LogInformation("CardPointe {Path}: HTTP {Status}, respstat {Stat}, respcode {Code} {Text}, retref {Retref}",
                path, (int)r.Status, Text(r.Root, "respstat") ?? "-", Text(r.Root, "respcode") ?? "-", Text(r.Root, "resptext") ?? "-", Text(r.Root, "retref") ?? "-");
        return r;
    }

    private static bool Approved((HttpStatusCode Status, JsonElement Root) r) => Ok(r.Status) && Text(r.Root, "respstat") == "A";

    private static string Reason((HttpStatusCode Status, JsonElement Root) r)
        => Text(r.Root, "resptext") ?? (r.Status == HttpStatusCode.Unauthorized ? "the API username or password was refused" : $"HTTP {(int)r.Status}");

    public override Task<PaymentResult> AuthorizeAsync(PaymentRequest req, CaptureMode mode, CancellationToken ct)
        => GuardAsync("authorize", async () =>
        {
            var row = await RowAsync(ct);
            if (string.IsNullOrWhiteSpace(req.PaymentToken))
                return PaymentResult.Failed("Please provide all card information.");

            var orderId = new string((req.OrderNumber ?? req.OrderId.ToString("N")).Where(char.IsLetterOrDigit).ToArray());
            var b = req.Customer?.BillTo;
            var body = new Dictionary<string, object?>
            {
                ["merchid"] = row.MerchantId, ["ecomind"] = "E", ["amount"] = Money(req.Amount), ["currency"] = req.CurrencyCode,
                ["account"] = req.PaymentToken, ["orderid"] = orderId, ["bin"] = "Y", ["profile"] = "Y",
                ["name"] = $"{b?.FirstName} {b?.LastName}".Trim(), ["address"] = b?.Line1, ["address2"] = b?.Line2, ["city"] = b?.City,
                ["region"] = b?.Region, ["postal"] = b?.PostalCode, ["country"] = b?.CountryCode, ["phone"] = b?.Phone,
                ["email"] = req.Customer?.Email, ["capture"] = AuthOnly(row) ? "N" : "Y",
            };

            (HttpStatusCode Status, JsonElement Root) r;
            try
            {
                r = await CallAsync(row, HttpMethod.Post, "auth", body, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                // No answer: the card may have been charged. Cancel by order id so a retry cannot charge it twice.
                Logger.LogWarning(ex, "CardPointe auth for {OrderId} got no answer; voiding by order id.", orderId);
                try { await CallAsync(row, HttpMethod.Post, "voidByOrderId", new { merchid = row.MerchantId, orderid = orderId }, ct); }
                catch (Exception inner) { Logger.LogError(inner, "CardPointe voidByOrderId for {OrderId} failed: check this order in CardPointe.", orderId); }
                return PaymentResult.Failed("The card processor did not answer. Please try again.");
            }

            var retref = Text(r.Root, "retref");
            string? product = null;
            if (r.Root.TryGetProperty("binInfo", out var bin)) product = Text(bin, "product");
            var details = new PaymentGatewayDetails
            {
                ResponseCode = Text(r.Root, "respstat"), ReasonCode = Text(r.Root, "respcode"), ResponseText = Text(r.Root, "resptext"),
                AuthCode = Text(r.Root, "authcode"), AvsResultCode = Text(r.Root, "avsresp"), CvvResultCode = Text(r.Root, "cvvresp"),
                CardType = product is not null && CardTypes.TryGetValue(product, out var t) ? t : null,
                CardLastFour = Last4(Text(r.Root, "token")),
                CustomerProfileId = Text(r.Root, "profileid"), CustomerPaymentProfileId = Text(r.Root, "acctid"),
            };
            if (!Approved(r) || string.IsNullOrWhiteSpace(retref))
                return PaymentResult.Failed(BuyerDeclined) with { Details = details with { ResponseText = Reason(r) } };

            // A partial approval leaves part of the order unpaid: give it back rather than ship it.
            if (decimal.TryParse(Text(r.Root, "amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var approved) && approved < req.Amount)
            {
                await CallAsync(row, HttpMethod.Post, "void", new { merchid = row.MerchantId, retref }, ct);
                return PaymentResult.Failed("The card could not cover the full amount. Please use another card.") with { Details = details };
            }

            return (AuthOnly(row) ? PaymentResult.Authorized(retref, retref) : PaymentResult.Captured(retref, req.Amount, retref, retref)) with { Details = details };
        });

    public override Task<PaymentResult> CaptureAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("capture", async () =>
        {
            var row = await RowAsync(ct);
            var retref = payment.AuthorizationId ?? TransactionOf(payment);
            var r = await CallAsync(row, HttpMethod.Post, "capture", new { merchid = row.MerchantId, retref, amount = Money(amount) }, ct);
            // Capture answers with the settlement state; respstat is not always present on it.
            var ok = Ok(r.Status) && (Text(r.Root, "respstat") ?? "A") == "A" && Text(r.Root, "retref") is not null;
            return ok ? PaymentResult.Captured(Text(r.Root, "retref"), amount, retref, retref) : PaymentResult.Failed($"CardPointe capture failed: {Reason(r)}");
        });

    public override Task<PaymentResult> RefundAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("refund", () => ReverseOrRefundAsync(payment, amount, ct));

    public Task<PaymentResult?> ReverseAsync(PaymentRecord payment, CancellationToken ct)
        => GuardNullable("cancel", () => ReverseOrRefundAsync(payment, payment.Amount - payment.RefundedAmount, ct));

    /// <summary>Unsettled: the whole transaction can only be voided. Settled: refund.</summary>
    private async Task<PaymentResult> ReverseOrRefundAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
    {
        var row = await RowAsync(ct);
        var retref = TransactionOf(payment);
        var state = await CallAsync(row, HttpMethod.Get, $"inquire/{Uri.EscapeDataString(retref)}/{Uri.EscapeDataString(row.MerchantId!)}", null, ct);
        var voidable = Ok(state.Status) && Text(state.Root, "voidable") == "Y";
        var refundable = Ok(state.Status) && Text(state.Root, "refundable") == "Y";

        if (voidable && amount >= payment.Amount && payment.RefundedAmount == 0m)
        {
            var v = await CallAsync(row, HttpMethod.Post, "void", new { merchid = row.MerchantId, retref }, ct);
            return Approved(v) ? Voided(retref) : PaymentResult.Failed($"CardPointe void failed: {Reason(v)}");
        }
        if (voidable && !refundable)
            return PaymentResult.Failed("This payment has not settled yet, so only a full refund (void) is possible. Try the partial refund after it settles.");

        var r = await CallAsync(row, HttpMethod.Post, "refund", new { merchid = row.MerchantId, retref, amount = Money(amount) }, ct);
        return Approved(r) ? Refunded(Text(r.Root, "retref"), retref, amount) : PaymentResult.Failed($"CardPointe refund failed: {Reason(r)}");
    }

    public async Task<GatewayTestResult> TestCredentialAsync(CardPointeCredential credential, CancellationToken ct)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var result = new GatewayTestResult { Environment = credential.IsProduction ? "Production" : "Sandbox" };
        if (!credential.IsConfigured)
        {
            result.Message = "API username, password, MID and site are all needed.";
            return result;
        }
        try
        {
            var r = await CallAsync(credential, HttpMethod.Get, $"inquireMerchant/{Uri.EscapeDataString(credential.MerchantId!)}", null, ct);
            result.Connected = Ok(r.Status);
            result.Message = result.Connected ? null : Reason(r);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            result.Message = ex.Message;
        }
        result.ElapsedMs = watch.ElapsedMilliseconds;
        return result;
    }
}

/// <summary>
/// Hosted PCI (pxyhpci form API): sale / auth / capture / credit / void. The card and CVV are mapped to tokens by Hosted
/// PCI's iframe; the checkout sends them with the expiry and card type as a JSON <see cref="PaymentRequest.PaymentToken"/>.
/// </summary>
public class HostedPciGatewayAdapter : PaymentMethodAdapterBase<HostedPciCredential>, IPaymentGatewayAdapter
{
    private sealed record CardToken(string? Cc, string? Cvv, string? CardType, string? ExpMonth, string? ExpYear);

    public HostedPciGatewayAdapter(ICredentialVault vault, IHttpClientFactory http, IApplicationDbContext db, ILogger<HostedPciGatewayAdapter> logger)
        : base(vault, http, db, logger) { }

    public override PaymentMethodType Method => PaymentMethodType.HostedPci;

    /// <summary>Posts one action; the answer is a query string. Keys are read with "_" for "." as PHP's parse_str did.</summary>
    private async Task<Dictionary<string, string>> CallAsync(HostedPciCredential row, string action, Dictionary<string, string?> fields, CancellationToken ct)
    {
        fields["apiVersion"] = "1.0.1";
        fields["apiType"] = "pxyhpci";
        fields["userName"] = row.ApiUser;
        fields["userPassKey"] = row.ApiPassword;
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{row.BaseUrl!.TrimEnd('/')}/iSynSApp/{action}.action")
        {
            Content = new FormUrlEncodedContent(fields.Where(f => f.Value is not null).Select(f => new KeyValuePair<string, string>(f.Key, f.Value!))),
        };
        using var response = await CreateClient().SendAsync(request, ct);
        var raw = await response.Content.ReadAsStringAsync(ct);
        return QueryHelpers.ParseQuery(raw.Trim()).ToDictionary(k => k.Key.Replace('.', '_'), k => k.Value.ToString(), StringComparer.OrdinalIgnoreCase);
    }

    private static string? Get(Dictionary<string, string> r, string key) => r.TryGetValue(key, out var v) && v.Length > 0 ? v : null;

    /// <summary>"status" says the call worked; the processor's own answer, when present, must be approved too.</summary>
    private static bool Approved(Dictionary<string, string> r)
        => string.Equals(Get(r, "status"), "success", StringComparison.OrdinalIgnoreCase)
           && (Get(r, "pxyResponse_responseStatus") is not { } s || string.Equals(s, "approved", StringComparison.OrdinalIgnoreCase));

    private static string Reason(Dictionary<string, string> r)
        => Get(r, "pxyResponse_responseStatus_description") ?? Get(r, "errFullMsg") ?? Get(r, "errId") ?? "the payment was not approved";

    private static Dictionary<string, string?> Transaction(HostedPciCredential row, decimal amount, string currency, string? merchantRef, string? processorRef)
        => new()
        {
            ["pxyTransaction.txnAmount"] = Money(amount), ["pxyTransaction.txnCurISO"] = currency,
            ["pxyTransaction.merchantRefId"] = merchantRef, ["pxyTransaction.txnPayName"] = row.PaymentProfile,
            ["pxyTransaction.processorRefId"] = processorRef,
        };

    private static void Location(Dictionary<string, string?> f, string prefix, PaymentAddress? a)
    {
        if (a is null) return;
        f[$"pxyCustomerInfo.{prefix}.firstName"] = a.FirstName;
        f[$"pxyCustomerInfo.{prefix}.lastName"] = a.LastName;
        f[$"pxyCustomerInfo.{prefix}.address"] = a.Line1;
        f[$"pxyCustomerInfo.{prefix}.city"] = a.City;
        f[$"pxyCustomerInfo.{prefix}.state"] = a.Region;
        f[$"pxyCustomerInfo.{prefix}.zipCode"] = a.PostalCode;
        f[$"pxyCustomerInfo.{prefix}.country"] = a.CountryCode;
    }

    public override Task<PaymentResult> AuthorizeAsync(PaymentRequest req, CaptureMode mode, CancellationToken ct)
        => GuardAsync("authorize", async () =>
        {
            var row = await RowAsync(ct);
            CardToken? card = null;
            try { card = JsonSerializer.Deserialize<CardToken>(req.PaymentToken ?? "null", new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
            catch (JsonException) { /* reported below */ }
            var accepted = StripeCardTypes.Split(row.AcceptedCardTypes) is { Count: > 0 } list ? list : SaveHostedPciCredentialCommandValidator.CardTypes.ToList();
            if (card is null || string.IsNullOrWhiteSpace(card.Cc) || string.IsNullOrWhiteSpace(card.Cvv)
                || !int.TryParse(card.ExpMonth, out var month) || month is < 1 or > 12 || !int.TryParse(card.ExpYear, out var year) || year < 2000)
                return PaymentResult.Failed("Please provide all card information.");
            if (!accepted.Contains(card.CardType ?? string.Empty, StringComparer.OrdinalIgnoreCase))
                return PaymentResult.Failed("This card type is not accepted.");

            var f = Transaction(row, req.Amount, req.CurrencyCode, req.OrderNumber ?? req.OrderId.ToString("N"), null);
            f["pxyCreditCard.cardType"] = card.CardType!.ToLowerInvariant();
            f["pxyCreditCard.creditCardNumber"] = card.Cc;
            f["pxyCreditCard.expirationMonth"] = month.ToString("00", CultureInfo.InvariantCulture);
            f["pxyCreditCard.expirationYear"] = year.ToString(CultureInfo.InvariantCulture);
            f["pxyCreditCard.cardCodeVerification"] = card.Cvv;
            f["pxyOrder.description"] = "Website Order";
            f["pxyOrder.invoiceNumber"] = req.OrderNumber;
            f["pxyCustomerInfo.email"] = req.Customer?.Email;
            f["pxyCustomerInfo.customerIP"] = req.Customer?.CustomerIp;
            Location(f, "billingLocation", req.Customer?.BillTo);
            Location(f, "shippingLocation", req.Customer?.ShipTo);

            var r = await CallAsync(row, AuthOnly(row) ? "paymentAuth" : "paymentSale", f, ct);
            var id = Get(r, "pxyResponse_processorRefId");
            var details = new PaymentGatewayDetails
            {
                ResponseCode = Get(r, "status"), ResponseText = Reason(r), AvsResultCode = Get(r, "pxyResponse_responseAVS1"),
                CvvResultCode = Get(r, "pxyResponse_responseCVV1"), CardType = card.CardType, CardLastFour = Last4(card.Cc),
            };
            if (!Approved(r) || id is null)
                return PaymentResult.Failed(BuyerDeclined) with { Details = details };
            details = details with { ResponseText = Get(r, "pxyResponse_responseStatus_description") };
            return (AuthOnly(row) ? PaymentResult.Authorized(id, id) : PaymentResult.Captured(id, req.Amount, id, id)) with { Details = details };
        });

    public override Task<PaymentResult> CaptureAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("capture", async () =>
        {
            var row = await RowAsync(ct);
            var authId = payment.AuthorizationId ?? TransactionOf(payment);
            var r = await CallAsync(row, "paymentCapture", Transaction(row, amount, payment.CurrencyCode, (payment.OrderId ?? payment.Id).ToString("N"), authId), ct);
            return Approved(r)
                ? PaymentResult.Captured(Get(r, "pxyResponse_processorRefId") ?? authId, amount, authId, authId)
                : PaymentResult.Failed($"Hosted PCI capture failed: {Reason(r)}");
        });

    public override Task<PaymentResult> RefundAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("refund", async () => await CreditAsync(await RowAsync(ct), payment, amount, ct));

    private async Task<PaymentResult> CreditAsync(HostedPciCredential row, PaymentRecord payment, decimal amount, CancellationToken ct)
    {
        var id = TransactionOf(payment);
        var r = await CallAsync(row, "paymentCredit", Transaction(row, amount, payment.CurrencyCode, (payment.OrderId ?? payment.Id).ToString("N"), id), ct);
        return Approved(r) ? Refunded(Get(r, "pxyResponse_processorRefId"), id, amount) : PaymentResult.Failed($"Hosted PCI refund failed: {Reason(r)}");
    }

    /// <summary>Order cancelled: release a hold, refund a captured payment (voiding it while it is unsettled).</summary>
    public Task<PaymentResult?> ReverseAsync(PaymentRecord payment, CancellationToken ct)
        => GuardNullable("cancel", async () =>
        {
            var row = await RowAsync(ct);
            var outstanding = payment.Amount - payment.RefundedAmount;
            if (payment.Status != PaymentStatus.Authorized)
            {
                var credit = await CreditAsync(row, payment, outstanding, ct);
                if (credit.Success || payment.RefundedAmount > 0m) return credit;
            }
            var id = TransactionOf(payment);
            var r = await CallAsync(row, "paymentVoid", Transaction(row, outstanding, payment.CurrencyCode, (payment.OrderId ?? payment.Id).ToString("N"), id), ct);
            return Approved(r) ? Voided(id) : PaymentResult.Failed($"Hosted PCI void failed: {Reason(r)}");
        });
}

/// <summary>
/// FortisPay v2 (Zeamster): the buyer pays in Fortis' hosted pay form. The page only tells us the form finished; the
/// transaction is then read back from Fortis and must be ours, approved and for the right amount (the PHP site trusted
/// what the browser posted).
/// </summary>
public class FortisPayGatewayAdapter : PaymentMethodAdapterBase<FortisPayCredential>, IPaymentGatewayAdapter
{
    private const string SaleApproved = "101", AuthOnlyApproved = "102";

    private readonly IDateTimeProvider _clock;

    public FortisPayGatewayAdapter(ICredentialVault vault, IHttpClientFactory http, IApplicationDbContext db, IDateTimeProvider clock, ILogger<FortisPayGatewayAdapter> logger)
        : base(vault, http, db, logger) => _clock = clock;

    public override PaymentMethodType Method => PaymentMethodType.FortisPay;

    private async Task<(HttpStatusCode Status, JsonElement Root)> CallAsync(FortisPayCredential row, HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var r = Request(method, $"{row.BaseUrl!.TrimEnd('/')}/v2/{path}", body);
        r.Headers.Add("developer-id", row.DeveloperId);
        r.Headers.Add("user-id", row.UserId);
        r.Headers.Add("user-api-key", row.ApiKey);
        return await JsonAsync(r, ct);
    }

    private static JsonElement Transaction(JsonElement root) => root.TryGetProperty("transaction", out var t) ? t : root;

    private static string Reason((HttpStatusCode Status, JsonElement Root) r)
    {
        var t = Transaction(r.Root);
        return Text(t, "verbiage") ?? Text(r.Root, "message")
            ?? (r.Root.TryGetProperty("errors", out var e) ? Clip(e.GetRawText()) : $"HTTP {(int)r.Status}");
    }

    private static string Clip(string s) => s.Length > 300 ? s[..300] : s;

    public override Task<PaymentResult> AuthorizeAsync(PaymentRequest req, CaptureMode mode, CancellationToken ct)
        => GuardAsync("authorize", async () =>
        {
            var row = await RowAsync(ct);
            var bill = req.Customer?.BillTo;
            // Our own id for this attempt: Fortis stores it on the transaction, which ties the result to this order.
            var apiId = Guid.NewGuid().ToString("N");
            var transaction = new Dictionary<string, object?>
            {
                ["payment_method"] = "cc", ["action"] = AuthOnly(row) ? "authonly" : "sale", ["transaction_amount"] = Money(req.Amount),
                ["location_id"] = row.LocationId, ["transaction_api_id"] = apiId, ["order_num"] = Clip20(req.OrderNumber),
                ["billing_street"] = bill?.Line1, ["billing_city"] = bill?.City, ["billing_state"] = bill?.Region, ["billing_zip"] = bill?.PostalCode,
                ["account_holder_name"] = bill is null ? null : $"{bill.FirstName} {bill.LastName}".Trim(),
                ["stylesheet_url"] = row.StylesheetUrl, ["parent_send_message"] = 1, ["display_close_button"] = false, ["show_cvv"] = 1, ["show_zip"] = 1,
            };
            foreach (var key in transaction.Where(k => k.Value is null or "").Select(k => k.Key).ToList()) transaction.Remove(key);

            var json = JsonSerializer.Serialize(new { transaction });
            var timestamp = new DateTimeOffset(DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc)).ToUnixTimeSeconds();
            var hash = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(row.HashKey!), Encoding.UTF8.GetBytes($"{row.UserId}{timestamp}"))).ToLowerInvariant();
            var url = $"{row.BaseUrl!.TrimEnd('/')}/v2/payform?developer-id={Uri.EscapeDataString(row.DeveloperId!)}&hash-key={hash}" +
                      $"&user-id={Uri.EscapeDataString(row.UserId!)}&timestamp={timestamp}&data={Convert.ToHexString(Encoding.UTF8.GetBytes(json)).ToLowerInvariant()}";

            return PaymentResult.ClientActionRequired(apiId, new Dictionary<string, string>
            {
                ["provider"] = "fortispay", ["url"] = url, ["currency"] = req.CurrencyCode,
            });
        });

    private static string? Clip20(string? s) => s is { Length: > 20 } ? s.Replace("ORD-", string.Empty) is { Length: <= 20 } t ? t : s[..20] : s;

    public override Task<PaymentResult> VerifyClientPaymentAsync(PaymentRecord payment, IReadOnlyDictionary<string, string> data, CancellationToken ct)
        => GuardAsync("verify", async () =>
        {
            var row = await RowAsync(ct);
            var apiId = payment.GatewayReference;
            if (string.IsNullOrWhiteSpace(apiId))
                return PaymentResult.Failed("There is no FortisPay payment to check.", PaymentStatus.Pending);

            JsonElement txn;
            if (data.TryGetValue("id", out var id) && !string.IsNullOrWhiteSpace(id))
            {
                var r = await CallAsync(row, HttpMethod.Get, $"transactions/{Uri.EscapeDataString(id)}", null, ct);
                if (!Ok(r.Status)) return PaymentResult.Failed($"FortisPay lookup failed: {Reason(r)}", PaymentStatus.Pending);
                txn = Transaction(r.Root);
            }
            else
            {
                // The page never reported an id (closed, network): look the attempt up by our own id.
                var r = await CallAsync(row, HttpMethod.Get, $"transactions?transaction_api_id={apiId}", null, ct);
                if (!Ok(r.Status) || !r.Root.TryGetProperty("transactions", out var list) || list.ValueKind != JsonValueKind.Array)
                    return PaymentResult.Failed("Your payment was not completed.", PaymentStatus.Pending);
                txn = list.EnumerateArray().Select(Transaction).FirstOrDefault(t => Text(t, "transaction_api_id") == apiId);
                if (txn.ValueKind != JsonValueKind.Object)
                    return PaymentResult.Failed("Your payment was not completed.", PaymentStatus.Pending);
            }

            if (Text(txn, "transaction_api_id") != apiId || Text(txn, "location_id") is { } loc && loc != row.LocationId)
                return PaymentResult.Failed("This FortisPay payment does not belong to this order.", PaymentStatus.Pending);
            var status = Text(txn, "status_id");
            var txnId = Text(txn, "id");
            var details = new PaymentGatewayDetails
            {
                ResponseCode = status, ReasonCode = Text(txn, "reason_code_id"), ResponseText = Text(txn, "verbiage"), AuthCode = Text(txn, "auth_code"),
                AvsResultCode = Text(txn, "avs"), CvvResultCode = Text(txn, "cvv_response"), CardType = Text(txn, "account_type"), CardLastFour = Text(txn, "last_four"),
            };
            if (status is not (SaleApproved or AuthOnlyApproved) || string.IsNullOrWhiteSpace(txnId))
                return PaymentResult.Failed(BuyerDeclined, PaymentStatus.Pending) with { Details = details };
            if (!decimal.TryParse(Text(txn, "transaction_amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var paid) || paid != payment.Amount)
                return PaymentResult.Failed($"FortisPay amount mismatch: expected {Money(payment.Amount)}.", PaymentStatus.Pending) with { Details = details };

            return (status == AuthOnlyApproved ? PaymentResult.Authorized(txnId, apiId) : PaymentResult.Captured(txnId, paid, txnId, apiId)) with { Details = details };
        });

    public override Task<PaymentResult> CaptureAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("capture", async () =>
        {
            var row = await RowAsync(ct);
            var id = payment.AuthorizationId ?? TransactionOf(payment);
            var r = await CallAsync(row, HttpMethod.Put, $"transactions/{Uri.EscapeDataString(id)}",
                new { transaction = new { action = "authcomplete", transaction_amount = Money(amount) } }, ct);
            return Ok(r.Status) && Text(Transaction(r.Root), "status_id") is null or SaleApproved
                ? PaymentResult.Captured(Text(Transaction(r.Root), "id") ?? id, amount, id, payment.GatewayReference)
                : PaymentResult.Failed($"FortisPay capture failed: {Reason(r)}");
        });

    public override Task<PaymentResult> RefundAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("refund", async () => await RefundCoreAsync(await RowAsync(ct), payment, amount, ct));

    private async Task<PaymentResult> RefundCoreAsync(FortisPayCredential row, PaymentRecord payment, decimal amount, CancellationToken ct)
    {
        var id = TransactionOf(payment);
        var r = await CallAsync(row, HttpMethod.Post, "transactions", new
        {
            transaction = new { action = "refund", payment_method = "cc", previous_transaction_id = id, transaction_amount = Money(amount), location_id = row.LocationId },
        }, ct);
        var t = Transaction(r.Root);
        // A created transaction can still be a decline (status 301).
        return Ok(r.Status) && Text(t, "id") is { } refundId && Text(t, "status_id") != "301"
            ? Refunded(refundId, id, amount)
            : PaymentResult.Failed($"FortisPay refund failed: {Reason(r)}");
    }

    /// <summary>Order cancelled: void while that is still possible, otherwise refund.</summary>
    public Task<PaymentResult?> ReverseAsync(PaymentRecord payment, CancellationToken ct)
        => GuardNullable("cancel", async () =>
        {
            var row = await RowAsync(ct);
            var id = TransactionOf(payment);
            if (payment.RefundedAmount == 0m)
            {
                var r = await CallAsync(row, HttpMethod.Put, $"transactions/{Uri.EscapeDataString(id)}", new { transaction = new { action = "void" } }, ct);
                if (Ok(r.Status)) return Voided(id);
                if (payment.Status == PaymentStatus.Authorized || (int)r.Status >= 500)
                    return PaymentResult.Failed($"FortisPay void failed: {Reason(r)}");
            }
            return await RefundCoreAsync(row, payment, payment.Amount - payment.RefundedAmount, ct);
        });
}

/// <summary>
/// Affirm (charges API, as on the PHP site): the buyer applies in Affirm's window, which returns a checkout token; the
/// token is authorized server-side, checked against the order, and captured for "Checkout" transaction type.
/// </summary>
public class AffirmGatewayAdapter : PaymentMethodAdapterBase<AffirmCredential>, IPaymentGatewayAdapter
{
    public AffirmGatewayAdapter(ICredentialVault vault, IHttpClientFactory http, IApplicationDbContext db, ILogger<AffirmGatewayAdapter> logger)
        : base(vault, http, db, logger) { }

    public override PaymentMethodType Method => PaymentMethodType.Affirm;

    private async Task<(HttpStatusCode Status, JsonElement Root)> CallAsync(AffirmCredential row, HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var host = string.IsNullOrWhiteSpace(row.BaseUrl) ? (row.IsProduction ? "https://api.affirm.com" : "https://sandbox.affirm.com") : row.BaseUrl.TrimEnd('/');
        return await JsonAsync(Basic(Request(method, $"{host}/api/v2/charges{path}", body), row.PublicKey!, row.PrivateKey!), ct);
    }

    private static string Reason((HttpStatusCode Status, JsonElement Root) r) => Text(r.Root, "message") ?? $"HTTP {(int)r.Status}";

    private static object? Contact(Address? a) => a is null ? null : new
    {
        name = new { first = a.FirstName, last = a.LastName },
        address = new { line1 = a.AddressLine1, line2 = a.AddressLine2, city = a.City, state = a.StateProvince, zipcode = a.PostalCode, country = a.CountryCode },
        phone_number = a.PhoneNumber,
        email = a.Email,
    };

    public override Task<PaymentResult> AuthorizeAsync(PaymentRequest req, CaptureMode mode, CancellationToken ct)
        => GuardAsync("authorize", async () =>
        {
            var row = await RowAsync(ct);
            if (!string.Equals(req.CurrencyCode, "USD", StringComparison.OrdinalIgnoreCase))
                return PaymentResult.Failed("Affirm is only available for orders in US dollars.");
            var order = await Db.Orders.AsNoTracking().AsSplitQuery().Include(o => o.Lines)
                .Include(o => o.ShippingAddress).Include(o => o.BillingAddress)
                .FirstOrDefaultAsync(o => o.Id == req.OrderId, ct);
            if (order is null)
                return PaymentResult.Failed("The order could not be found.");

            var checkout = JsonSerializer.Serialize(new
            {
                merchant = new
                {
                    // Filled in by the page when blank: it knows its own address.
                    user_confirmation_url = row.ConfirmationUrl ?? string.Empty,
                    user_cancel_url = row.CancelUrl ?? string.Empty,
                    user_confirmation_url_action = "GET",
                    name = row.MerchantName,
                },
                shipping = Contact(order.ShippingAddress),
                billing = Contact(order.BillingAddress ?? order.ShippingAddress),
                items = order.Lines.Select(l => new
                {
                    display_name = l.ProductName, sku = l.Sku ?? l.ProductId.ToString(), unit_price = ToMinorUnits(l.UnitPrice), qty = l.Quantity,
                }),
                metadata = new { mode = "modal" },
                order_id = order.OrderNumber,
                currency = "USD",
                shipping_amount = ToMinorUnits(order.ShippingTotal),
                tax_amount = ToMinorUnits(order.TaxTotal),
                total = ToMinorUnits(req.Amount),
            });

            return PaymentResult.ClientActionRequired(order.OrderNumber, new Dictionary<string, string>
            {
                ["provider"] = "affirm", ["keyId"] = row.PublicKey!, ["currency"] = "USD", ["checkout"] = checkout,
                ["scriptUrl"] = !string.IsNullOrWhiteSpace(row.JsUrl) ? row.JsUrl
                    : row.IsProduction ? "https://cdn1.affirm.com/js/v2/affirm.js" : "https://cdn1-sandbox.affirm.com/js/v2/affirm.js",
            });
        });

    public override Task<PaymentResult> VerifyClientPaymentAsync(PaymentRecord payment, IReadOnlyDictionary<string, string> data, CancellationToken ct)
        => GuardAsync("verify", async () =>
        {
            var row = await RowAsync(ct);
            if (!data.TryGetValue("checkout_token", out var token) || string.IsNullOrWhiteSpace(token))
                return PaymentResult.Failed("Affirm did not return a checkout token.", PaymentStatus.Pending);

            var auth = await CallAsync(row, HttpMethod.Post, string.Empty, new { checkout_token = token }, ct);
            var id = Text(auth.Root, "id");
            if (!Ok(auth.Status) || string.IsNullOrWhiteSpace(id))
                return PaymentResult.Failed($"Affirm did not approve the payment: {Reason(auth)}", PaymentStatus.Pending);

            // The charge must be for this order and amount; otherwise release it.
            var orderId = Text(auth.Root, "order_id")
                ?? (auth.Root.TryGetProperty("details", out var d) ? Text(d, "order_id") : null);
            if (Text(auth.Root, "amount") != ToMinorUnits(payment.Amount).ToString(CultureInfo.InvariantCulture)
                || (orderId is not null && payment.GatewayReference is not null && orderId != payment.GatewayReference))
            {
                await CallAsync(row, HttpMethod.Post, $"/{Uri.EscapeDataString(id)}/void", new { }, ct);
                return PaymentResult.Failed("The Affirm approval does not match this order.", PaymentStatus.Pending);
            }

            if (AuthOnly(row))
                return PaymentResult.Authorized(id, payment.GatewayReference);
            var capture = await CallAsync(row, HttpMethod.Post, $"/{Uri.EscapeDataString(id)}/capture", new { order_id = payment.GatewayReference }, ct);
            if (Ok(capture.Status))
                return PaymentResult.Captured(id, payment.Amount, id, payment.GatewayReference);
            // Approved but not captured yet: the order stands, staff capture it with "Charge".
            Logger.LogWarning("Affirm capture of {ChargeId} failed: {Reason}", id, Reason(capture));
            return PaymentResult.Authorized(id, payment.GatewayReference);
        });

    public override Task<PaymentResult> CaptureAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("capture", async () =>
        {
            if (amount != (payment.AuthorizedAmount ?? payment.Amount))
                return PaymentResult.Failed("Affirm captures the full authorized amount only. Capture it, then refund the difference.");
            var row = await RowAsync(ct);
            var id = payment.AuthorizationId ?? TransactionOf(payment);
            var r = await CallAsync(row, HttpMethod.Post, $"/{Uri.EscapeDataString(id)}/capture", new { order_id = payment.GatewayReference }, ct);
            // The charge id stays the transaction id: refunds are made against it.
            return Ok(r.Status) ? PaymentResult.Captured(id, amount, id, payment.GatewayReference) : PaymentResult.Failed($"Affirm capture failed: {Reason(r)}");
        });

    public override Task<PaymentResult> RefundAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
        => GuardAsync("refund", () => ReverseOrRefundAsync(payment, amount, ct));

    public Task<PaymentResult?> ReverseAsync(PaymentRecord payment, CancellationToken ct)
        => GuardNullable("cancel", () => ReverseOrRefundAsync(payment, payment.Amount - payment.RefundedAmount, ct));

    private async Task<PaymentResult> ReverseOrRefundAsync(PaymentRecord payment, decimal amount, CancellationToken ct)
    {
        var row = await RowAsync(ct);
        var id = payment.AuthorizationId ?? TransactionOf(payment);
        var charge = await CallAsync(row, HttpMethod.Get, $"/{Uri.EscapeDataString(id)}", null, ct);
        if (!Ok(charge.Status))
            return PaymentResult.Failed($"Affirm lookup failed: {Reason(charge)}");
        switch (Text(charge.Root, "status"))
        {
            case "authorized" when amount >= payment.Amount:
            {
                var v = await CallAsync(row, HttpMethod.Post, $"/{Uri.EscapeDataString(id)}/void", new { }, ct);
                return Ok(v.Status) ? Voided(id) : PaymentResult.Failed($"Affirm void failed: {Reason(v)}");
            }
            case "authorized":
                return PaymentResult.Failed("You cannot apply a credit with Affirm until the charge is captured.");
            case "refunded":
                return PaymentResult.Failed("This order has already been refunded with Affirm.");
            case "voided":
                return PaymentResult.Failed("This Affirm charge has been voided.");
            default:
            {
                var r = await CallAsync(row, HttpMethod.Post, $"/{Uri.EscapeDataString(id)}/refund", new { amount = ToMinorUnits(amount) }, ct);
                return Ok(r.Status) ? Refunded(Text(r.Root, "id"), id, amount) : PaymentResult.Failed($"Affirm refund failed: {Reason(r)}");
            }
        }
    }
}
