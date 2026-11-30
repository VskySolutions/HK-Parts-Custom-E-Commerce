using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Credentials;
using HKPartsEcommerce.Infrastructure.Payments.Adapters;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Payments;

/// <summary>The PHP payment methods PO, Affirm, Hosted PCI, FortisPay and CardPointe, against fake gateways.</summary>
public class PhpPaymentMethodsTests : GiftCertificateTestBase
{
    private sealed class PlainProtector : ICredentialProtector
    {
        public string Protect(string plaintext) => plaintext;
        public string Unprotect(string ciphertext) => ciphertext;
        public string? TryUnprotect(string ciphertext) => ciphertext;
    }

    private sealed class FakeGateway : HttpMessageHandler, IHttpClientFactory
    {
        public List<(string Method, string Url, string Body)> Calls { get; } = new();
        public Func<string, string, (HttpStatusCode, string)> Answer { get; set; } = (_, _) => (HttpStatusCode.OK, "{}");
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
            var url = request.RequestUri!.ToString();
            Calls.Add((request.Method.Method, url, body));
            var (status, text) = Answer(request.Method.Method, url);
            return new HttpResponseMessage(status) { Content = new StringContent(text, Encoding.UTF8) };
        }
    }

    private readonly FakeGateway _http = new();

    private void Seed<T>(T row) where T : PaymentMethodCredentialBase
    {
        using var db = NewContext();
        row.Name = "Test";
        row.Active = true;
        db.Add(row);
        db.SaveChanges();
    }

    private CredentialVault Vault(Infrastructure.Persistence.AppDbContext db) => new(new PlainProtector(), db);
    private CardPointeGatewayAdapter CardPointe(Infrastructure.Persistence.AppDbContext db) => new(Vault(db), _http, db, NullLogger<CardPointeGatewayAdapter>.Instance);
    private HostedPciGatewayAdapter HostedPci(Infrastructure.Persistence.AppDbContext db) => new(Vault(db), _http, db, NullLogger<HostedPciGatewayAdapter>.Instance);
    private FortisPayGatewayAdapter Fortis(Infrastructure.Persistence.AppDbContext db) => new(Vault(db), _http, db, Clock, NullLogger<FortisPayGatewayAdapter>.Instance);
    private AffirmGatewayAdapter Affirm(Infrastructure.Persistence.AppDbContext db) => new(Vault(db), _http, db, NullLogger<AffirmGatewayAdapter>.Instance);

    private static PaymentRequest Request(PaymentMethodType method, string? token = null, string? po = null) =>
        new(Guid.NewGuid(), method, 50.25m, "USD", token, OrderNumber: "ORD-1",
            Customer: new PaymentCustomer(null, "a@b.com", new PaymentAddress("A", "B", null, "1 Main", null, "Austin", "TX", "78701", "US"), null, null, po));

    private static PaymentRecord Paid(PaymentMethodType method, PaymentStatus status = PaymentStatus.Captured) => new()
    {
        Method = method, Status = status, Amount = 50.25m, AuthorizedAmount = 50.25m, AuthorizationId = "T1", TransactionId = "T1", GatewayReference = "T1",
    };

    private static CardPointeCredential CardPointeRow(string type = "AuthCapture") => new() { ApiUsername = "u", ApiPassword = "p", MerchantId = "M1", Site = "fts", TransactionType = type };
    private static HostedPciCredential HpciRow(string type = "AuthCapture") => new() { ApiUser = "u", ApiPassword = "p", BaseUrl = "https://hpci.test/", SiteId = "1", Location = "L", PaymentProfile = "DEF", TransactionType = type };
    private static FortisPayCredential FortisRow(string type = "AuthCapture") => new() { LocationId = "loc", DeveloperId = "dev", UserId = "usr", ApiKey = "k", HashKey = "h", BaseUrl = "https://fortis.test", TransactionType = type };
    private static AffirmCredential AffirmRow(string type = "AuthCapture") => new() { PublicKey = "pub", PrivateKey = "priv", BaseUrl = "https://affirm.test", TransactionType = type };

    // ---- PO ----

    [Fact]
    public async Task Purchase_order_needs_a_number_and_awaits_payment()
    {
        IPaymentGatewayAdapter po = new PurchaseOrderGatewayAdapter();
        Assert.False((await po.AuthorizeAsync(Request(PaymentMethodType.PurchaseOrder), CaptureMode.AuthorizeAndCapture, default)).Success);
        var ok = await po.AuthorizeAsync(Request(PaymentMethodType.PurchaseOrder, po: "PO-9"), CaptureMode.AuthorizeAndCapture, default);
        Assert.True(ok.Success);
        Assert.Equal(PaymentStatus.AwaitingPayment, ok.Status);
    }

    // ---- settings ----

    [Theory]
    [InlineData("Pending", true)]
    [InlineData("Processing", true)]
    [InlineData("Backorder", true)]
    [InlineData("Shipped", true)]
    [InlineData("Cancelled", true)]
    [InlineData("Delivered", false)]
    public void Default_order_status_offers_the_php_statuses(string status, bool valid)
    {
        Assert.Equal(valid, new SaveCardPointeCredentialCommandValidator().Validate(new SaveCardPointeCredentialCommand
        { Name = "x", ApiUsername = "u", ApiPassword = "p", MerchantId = "m", Site = "fts", DefaultOrderStatus = status }).IsValid);
        Assert.Equal(valid, new SaveAuthorizeNetCredentialCommandValidator().Validate(new SaveAuthorizeNetCredentialCommand(
            null, "n", true, false, "https://apitest.authorize.net/xml/v1/request.api", "login", "tk", null, "client",
            DefaultOrderStatus: status)).IsValid);
    }

    [Fact]
    public async Task Authorize_net_keeps_its_sort_order()
    {
        await using var db = NewContext();
        var dto = await new SaveAuthorizeNetCredentialCommandHandler(db).Handle(new SaveAuthorizeNetCredentialCommand(
            null, "Sandbox", true, false, "https://apitest.authorize.net/xml/v1/request.api", "login", "tk-1234", null, "client",
            DefaultOrderStatus: "Backorder", SortOrder: -3), default);
        Assert.Equal(-3, dto.SortOrder);
        Assert.Equal("Backorder", dto.DefaultOrderStatus);
    }

    [Fact]
    public async Task Secrets_are_masked_kept_when_blank_and_the_row_decides_availability()
    {
        Guid id;
        await using (var db = NewContext())
        {
            var dto = await new SaveCardPointeCredentialCommandHandler(db).Handle(new SaveCardPointeCredentialCommand
            {
                Name = "CP", Active = true, ApiUsername = "u", ApiPassword = "long-password-9876", MerchantId = "M1", Site = "fts", DisplayName = "Credit Card", MinOrderAmount = 5m,
            }, default);
            id = dto.Id;
            Assert.Equal("••••9876", dto.ApiPasswordMasked);
        }
        await using (var db = NewContext())
            await new SaveCardPointeCredentialCommandHandler(db).Handle(new SaveCardPointeCredentialCommand
            { Id = id, Name = "CP", Active = true, ApiUsername = "u", MerchantId = "M1", Site = "fts" }, default);
        await using (var db = NewContext())
        {
            Assert.Equal("long-password-9876", db.CardPointeCredentials.Single(c => c.Id == id).ApiPassword);
            Assert.NotNull(await Vault(db).GetResolvedCredentialAsync("cardpointe", default));
            Assert.Null(await Vault(db).GetResolvedCredentialAsync("affirm", default));
            var cfg = await new GetPublicHostedCardConfigQueryHandler(db).Handle(new GetPublicHostedCardConfigQuery(PaymentMethodType.CardPointe), default);
            Assert.StartsWith("https://fts-uat.cardconnect.com/itoke/", cfg.TokenizerUrl);
            // Without custom CSS the frame still gets the checkout's field styling and labels.
            Assert.Contains("&css=" + Uri.EscapeDataString(GetPublicHostedCardConfigQueryHandler.CardPointeCss), cfg.TokenizerUrl);
            Assert.Contains("orientation=vertical", cfg.TokenizerUrl);
            Assert.Contains("cardlabel=Card%20number", cfg.TokenizerUrl);
        }
        Assert.False(new SaveCardPointeCredentialCommandValidator().Validate(new SaveCardPointeCredentialCommand
        { Name = "x", ApiUsername = "u", ApiPassword = "p", MerchantId = "m", Site = "evil.com/x" }).IsValid);
    }

    // ---- CardPointe ----

    [Theory]
    [InlineData("AuthCapture", PaymentStatus.Captured, "\"capture\":\"Y\"")]
    [InlineData("AuthOnly", PaymentStatus.Authorized, "\"capture\":\"N\"")]
    public async Task CardPointe_charges_or_holds_the_full_amount(string type, PaymentStatus expected, string capture)
    {
        Seed(CardPointeRow(type));
        _http.Answer = (_, _) => (HttpStatusCode.OK, """{"respstat":"A","retref":"R1","amount":"50.25","token":"9418594164541111","authcode":"OK1","binInfo":{"product":"V"}}""");
        await using var db = NewContext();
        var r = await CardPointe(db).AuthorizeAsync(Request(PaymentMethodType.CardPointe, "tok"), CaptureMode.AuthorizeAndCapture, default);
        Assert.Equal(expected, r.Status);
        Assert.Equal("1111", r.Details!.CardLastFour);
        Assert.Equal("Visa", r.Details.CardType);
        Assert.Contains(capture, _http.Calls[0].Body);
        Assert.Contains("\"amount\":\"50.25\"", _http.Calls[0].Body);
    }

    [Fact]
    public async Task CardPointe_decline_partial_approval_and_timeout_never_take_the_order()
    {
        Seed(CardPointeRow());
        await using var db = NewContext();
        _http.Answer = (_, _) => (HttpStatusCode.OK, """{"respstat":"C","resptext":"Declined"}""");
        Assert.False((await CardPointe(db).AuthorizeAsync(Request(PaymentMethodType.CardPointe, "tok"), default, default)).Success);

        _http.Answer = (_, u) => (HttpStatusCode.OK, """{"respstat":"A","retref":"R1","amount":"20.00"}""");
        Assert.False((await CardPointe(db).AuthorizeAsync(Request(PaymentMethodType.CardPointe, "tok"), default, default)).Success);
        Assert.EndsWith("/void", _http.Calls[^1].Url);

        _http.Answer = (_, u) => u.EndsWith("/auth") ? throw new HttpRequestException("lost") : (HttpStatusCode.OK, "{}");
        Assert.False((await CardPointe(db).AuthorizeAsync(Request(PaymentMethodType.CardPointe, "tok"), default, default)).Success);
        Assert.EndsWith("/voidByOrderId", _http.Calls[^1].Url);
    }

    [Fact]
    public async Task CardPointe_voids_unsettled_and_refunds_settled()
    {
        Seed(CardPointeRow());
        await using var db = NewContext();
        _http.Answer = (_, u) => (HttpStatusCode.OK, u.Contains("/inquire/") ? """{"voidable":"Y","refundable":"N"}""" : """{"respstat":"A","retref":"R2"}""");
        Assert.Equal(PaymentStatus.Voided, (await CardPointe(db).RefundAsync(Paid(PaymentMethodType.CardPointe), 50.25m, default)).Status);
        Assert.False((await CardPointe(db).RefundAsync(Paid(PaymentMethodType.CardPointe), 10m, default)).Success);

        _http.Answer = (_, u) => (HttpStatusCode.OK, u.Contains("/inquire/") ? """{"voidable":"N","refundable":"Y"}""" : """{"respstat":"A","retref":"R2"}""");
        var refund = await CardPointe(db).RefundAsync(Paid(PaymentMethodType.CardPointe), 10m, default);
        Assert.Equal(PaymentStatus.Refunded, refund.Status);
        Assert.Contains("\"amount\":\"10.00\"", _http.Calls[^1].Body);
    }

    // ---- Hosted PCI ----

    private const string HpciCard = """{"cc":"4242000000004242","cvv":"300","cardType":"Visa","expMonth":"05","expYear":"2030"}""";

    [Fact]
    public async Task HostedPci_sale_auth_decline_and_capture()
    {
        Seed(HpciRow());
        await using var db = NewContext();
        _http.Answer = (_, _) => (HttpStatusCode.OK, "status=success&pxyResponse.responseStatus=approved&pxyResponse.processorRefId=P1&pxyResponse.responseAVS1=Y");
        var sale = await HostedPci(db).AuthorizeAsync(Request(PaymentMethodType.HostedPci, HpciCard), default, default);
        Assert.Equal(PaymentStatus.Captured, sale.Status);
        Assert.Equal("P1", sale.TransactionId);
        Assert.Equal("Y", sale.Details!.AvsResultCode);
        Assert.Equal("https://hpci.test/iSynSApp/paymentSale.action", _http.Calls[^1].Url);
        Assert.Contains("pxyCreditCard.cardType=visa", _http.Calls[^1].Body);
        Assert.Contains("merchantRefId=ORD-1", _http.Calls[^1].Body);

        // The call worked but the processor declined: PHP looked at "status" only.
        _http.Answer = (_, _) => (HttpStatusCode.OK, "status=success&pxyResponse.responseStatus=declined&pxyResponse.processorRefId=P2");
        Assert.False((await HostedPci(db).AuthorizeAsync(Request(PaymentMethodType.HostedPci, HpciCard), default, default)).Success);
        Assert.False((await HostedPci(db).AuthorizeAsync(Request(PaymentMethodType.HostedPci, "nonsense"), default, default)).Success);

        _http.Answer = (_, _) => (HttpStatusCode.OK, "status=success&pxyResponse.processorRefId=P3");
        Assert.Equal("P3", (await HostedPci(db).CaptureAsync(Paid(PaymentMethodType.HostedPci, PaymentStatus.Authorized), 50.25m, default)).TransactionId);
        Assert.Contains("processorRefId=T1", _http.Calls[^1].Body);
    }

    [Fact]
    public async Task HostedPci_credit_and_void()
    {
        Seed(HpciRow());
        await using var db = NewContext();
        _http.Answer = (_, _) => (HttpStatusCode.OK, "status=success&pxyResponse.processorRefId=C1");
        Assert.True((await HostedPci(db).RefundAsync(Paid(PaymentMethodType.HostedPci), 10m, default)).Success);
        Assert.EndsWith("paymentCredit.action", _http.Calls[^1].Url);
        var reversed = await HostedPci(db).ReverseAsync(Paid(PaymentMethodType.HostedPci, PaymentStatus.Authorized), default);
        Assert.Equal(PaymentStatus.Voided, reversed!.Status);
        Assert.EndsWith("paymentVoid.action", _http.Calls[^1].Url);
    }

    // ---- FortisPay ----

    [Fact]
    public async Task Fortis_opens_a_signed_form_and_trusts_only_the_transaction_read_back()
    {
        Seed(FortisRow());
        await using var db = NewContext();
        var start = await Fortis(db).AuthorizeAsync(Request(PaymentMethodType.FortisPay), default, default);
        var url = start.ClientAction!["url"];
        Assert.StartsWith("https://fortis.test/v2/payform?developer-id=dev&hash-key=", url);
        var json = Encoding.UTF8.GetString(Convert.FromHexString(url[(url.IndexOf("&data=") + 6)..]));
        Assert.Contains("\"action\":\"sale\"", json);
        Assert.Contains("\"transaction_amount\":\"50.25\"", json);

        var apiId = start.GatewayReference!;
        var payment = new PaymentRecord { Method = PaymentMethodType.FortisPay, Amount = 50.25m, GatewayReference = apiId };
        string Txn(string api, string status, string amount) => $$$"""{"transaction":{"id":"F1","transaction_api_id":"{{{api}}}","location_id":"loc","status_id":{{{status}}},"transaction_amount":"{{{amount}}}","last_four":"4242","account_type":"visa"}}""";
        var data = new Dictionary<string, string> { ["id"] = "F1" };

        _http.Answer = (_, _) => (HttpStatusCode.OK, Txn(apiId, "101", "50.25"));
        var ok = await Fortis(db).VerifyClientPaymentAsync(payment, data, default);
        Assert.Equal(PaymentStatus.Captured, ok.Status);
        Assert.Equal("F1", ok.TransactionId);
        Assert.Equal("4242", ok.Details!.CardLastFour);

        _http.Answer = (_, _) => (HttpStatusCode.OK, Txn(apiId, "102", "50.25"));
        Assert.Equal(PaymentStatus.Authorized, (await Fortis(db).VerifyClientPaymentAsync(payment, data, default)).Status);
        _http.Answer = (_, _) => (HttpStatusCode.OK, Txn("someone-else", "101", "50.25"));
        Assert.False((await Fortis(db).VerifyClientPaymentAsync(payment, data, default)).Success);
        _http.Answer = (_, _) => (HttpStatusCode.OK, Txn(apiId, "101", "1.00"));
        Assert.False((await Fortis(db).VerifyClientPaymentAsync(payment, data, default)).Success);
        _http.Answer = (_, _) => (HttpStatusCode.OK, Txn(apiId, "301", "50.25"));
        Assert.False((await Fortis(db).VerifyClientPaymentAsync(payment, data, default)).Success);
    }

    [Fact]
    public async Task Fortis_captures_and_refunds_against_the_original_transaction()
    {
        Seed(FortisRow());
        await using var db = NewContext();
        _http.Answer = (_, _) => (HttpStatusCode.OK, """{"transaction":{"id":"F2","status_id":101}}""");
        Assert.True((await Fortis(db).CaptureAsync(Paid(PaymentMethodType.FortisPay, PaymentStatus.Authorized), 50.25m, default)).Success);
        Assert.Contains("authcomplete", _http.Calls[^1].Body);
        _http.Answer = (_, _) => (HttpStatusCode.Created, """{"transaction":{"id":"F3","status_id":111}}""");
        Assert.True((await Fortis(db).RefundAsync(Paid(PaymentMethodType.FortisPay), 10m, default)).Success);
        Assert.Contains("\"previous_transaction_id\":\"T1\"", _http.Calls[^1].Body);
        _http.Answer = (_, _) => (HttpStatusCode.UnprocessableEntity, """{"errors":{"transaction":["no"]}}""");
        Assert.False((await Fortis(db).RefundAsync(Paid(PaymentMethodType.FortisPay), 10m, default)).Success);
    }

    // ---- Affirm ----

    [Theory]
    [InlineData("AuthCapture", PaymentStatus.Captured)]
    [InlineData("AuthOnly", PaymentStatus.Authorized)]
    public async Task Affirm_authorizes_the_token_and_captures_for_checkout(string type, PaymentStatus expected)
    {
        Seed(AffirmRow(type));
        await using var db = NewContext();
        _http.Answer = (_, _) => (HttpStatusCode.OK, """{"id":"CH1","amount":5025,"order_id":"ORD-1"}""");
        var payment = new PaymentRecord { Method = PaymentMethodType.Affirm, Amount = 50.25m, GatewayReference = "ORD-1" };
        var r = await Affirm(db).VerifyClientPaymentAsync(payment, new Dictionary<string, string> { ["checkout_token"] = "t" }, default);
        Assert.Equal(expected, r.Status);
        Assert.Equal(type == "AuthCapture", _http.Calls.Any(c => c.Url.EndsWith("/CH1/capture")));
    }

    [Fact]
    public async Task Affirm_releases_an_approval_for_another_amount_and_refunds_by_status()
    {
        Seed(AffirmRow());
        await using var db = NewContext();
        _http.Answer = (_, _) => (HttpStatusCode.OK, """{"id":"CH1","amount":100}""");
        var payment = new PaymentRecord { Method = PaymentMethodType.Affirm, Amount = 50.25m, GatewayReference = "ORD-1" };
        Assert.False((await Affirm(db).VerifyClientPaymentAsync(payment, new Dictionary<string, string> { ["checkout_token"] = "t" }, default)).Success);
        Assert.EndsWith("/CH1/void", _http.Calls[^1].Url);

        _http.Answer = (m, _) => (HttpStatusCode.OK, m == "GET" ? """{"status":"captured"}""" : """{"id":"RF1"}""");
        Assert.True((await Affirm(db).RefundAsync(Paid(PaymentMethodType.Affirm), 10m, default)).Success);
        Assert.Contains("\"amount\":1000", _http.Calls[^1].Body);
        _http.Answer = (m, _) => (HttpStatusCode.OK, m == "GET" ? """{"status":"authorized"}""" : "{}");
        Assert.Equal(PaymentStatus.Voided, (await Affirm(db).RefundAsync(Paid(PaymentMethodType.Affirm), 50.25m, default)).Status);
        _http.Answer = (_, _) => (HttpStatusCode.OK, """{"status":"refunded"}""");
        Assert.False((await Affirm(db).RefundAsync(Paid(PaymentMethodType.Affirm), 10m, default)).Success);
    }
}
