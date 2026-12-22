using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Customers;
using HKPartsEcommerce.Application.Features.DataPump;
using HKPartsEcommerce.Application.Features.Settings;
using HKPartsEcommerce.Application.Features.Spam;
using HKPartsEcommerce.Application.Features.SystemTools;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Tools → System Information and Manage Cache.</summary>
[Route("api/admin/tools")]
[RequireModule(Modules.Settings)]
public class AdminSystemToolsController : ApiControllerBase
{
    private readonly IWebHostEnvironment _env;
    public AdminSystemToolsController(IWebHostEnvironment env) => _env = env;

    [HttpGet("system-info")]
    public async Task<ActionResult<SystemInfoDto>> SystemInfo(CancellationToken ct)
        => Ok(await Mediator.Send(new GetSystemInfoQuery(HttpContext.Connection.RemoteIpAddress?.ToString(), _env.EnvironmentName), ct));

    [HttpGet("cache")]
    public async Task<ActionResult<IReadOnlyList<CacheGroupInfo>>> CacheGroups(CancellationToken ct)
        => Ok(await Mediator.Send(new ListCacheGroupsQuery(), ct));

    /// <summary>Clears one group, or every group when <c>group</c> is omitted. Returns the entries removed.</summary>
    [HttpPost("cache/clear")]
    public async Task<ActionResult<object>> ClearCache([FromQuery] string? group, CancellationToken ct)
        => Ok(new { removed = await Mediator.Send(new ClearCacheCommand(group), ct) });
}

/// <summary>Tools → Spam Filter: settings, key check and the blocked-submission log.</summary>
[Route("api/admin/spam-filter")]
[RequireModule(Modules.Settings)]
public class AdminSpamFilterController : ApiControllerBase
{
    [HttpGet("settings")]
    public async Task<ActionResult<SpamFilterSettingsDto>> GetSettings(CancellationToken ct) => Ok(await Mediator.Send(new GetSpamFilterSettingsQuery(), ct));

    [HttpPut("settings")]
    public async Task<ActionResult<SpamFilterSettingsDto>> UpdateSettings([FromBody] UpdateSpamFilterSettingsCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command, ct));

    [HttpPost("verify-key")]
    public async Task<ActionResult<object>> VerifyKey([FromBody] VerifySpamFilterKeyCommand command, CancellationToken ct)
        => Ok(new { valid = await Mediator.Send(command, ct) });

    [HttpGet("log")]
    public async Task<ActionResult<PaginatedList<SpamLogEntryDto>>> Log([FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] string? search = null, [FromQuery] string? formType = null, CancellationToken ct = default)
        => Ok(await Mediator.Send(new ListSpamLogQuery(page, pageSize, search, formType), ct));

    [HttpGet("log/{id:guid}")]
    public async Task<ActionResult<SpamLogEntryDto>> LogEntry(Guid id, CancellationToken ct) => Ok(await Mediator.Send(new GetSpamLogEntryQuery(id), ct));

    [HttpDelete("log/{id:guid}")]
    public async Task<IActionResult> DeleteEntry(Guid id, CancellationToken ct)
    {
        await Mediator.Send(new DeleteSpamLogCommand(id), ct);
        return NoContent();
    }

    /// <summary>Clears the log; <c>olderThanDays</c> keeps the recent entries (0 = everything).</summary>
    [HttpDelete("log")]
    public async Task<ActionResult<object>> ClearLog([FromQuery] int olderThanDays = 0, CancellationToken ct = default)
        => Ok(new { removed = await Mediator.Send(new DeleteSpamLogCommand(null, olderThanDays), ct) });
}

/// <summary>Tools → Data Pump: inventory, group prices, images, Google Shopping and run status.</summary>
[Route("api/admin/data-pump")]
[RequireModule(Modules.Catalog)]
public class AdminDataPumpController : ApiControllerBase
{
    private const long CsvLimit = 20L * 1024 * 1024;
    private const long ZipLimit = 500L * 1024 * 1024;

    [HttpGet("batches")]
    public async Task<ActionResult<PaginatedList<DataBatchDto>>> Batches([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false,
        [FromQuery] string? type = null, CancellationToken ct = default)
        => Ok(await Mediator.Send(new ListDataBatchesQuery(page, pageSize, search, sortBy, sortDescending, type), ct));

    [HttpGet("batches/{id:guid}/errors")]
    public async Task<ActionResult<List<DataBatchErrorDto>>> BatchErrors(Guid id, CancellationToken ct) => Ok(await Mediator.Send(new GetDataBatchErrorsQuery(id), ct));

    [HttpDelete("batches/{id:guid}")]
    public async Task<IActionResult> DeleteBatch(Guid id, CancellationToken ct)
    {
        await Mediator.Send(new DeleteDataBatchCommand(id), ct);
        return NoContent();
    }

    [HttpPost("inventory/import")]
    [RequestSizeLimit(CsvLimit)]
    public async Task<ActionResult<DataBatchDto>> ImportInventory(IFormFile file, [FromForm] Guid storeId, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest("A non-empty CSV file is required.");
        return Ok(await Mediator.Send(new ImportInventoryCommand(await ReadAsync(file, ct), file.FileName, storeId), ct));
    }

    [HttpGet("inventory/export")]
    public async Task<IActionResult> ExportInventory([FromQuery] Guid? storeId, CancellationToken ct)
    {
        var f = await Mediator.Send(new ExportInventoryQuery(storeId), ct);
        return File(f.Content, f.ContentType, f.FileName);
    }

    [HttpPost("group-prices/import")]
    [RequestSizeLimit(CsvLimit)]
    public async Task<ActionResult<DataBatchDto>> ImportGroupPrices(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest("A non-empty CSV file is required.");
        return Ok(await Mediator.Send(new ImportGroupPricesCommand(await ReadAsync(file, ct), file.FileName), ct));
    }

    [HttpGet("group-prices/export")]
    public async Task<IActionResult> ExportGroupPrices([FromQuery] Guid? customerGroupId, CancellationToken ct)
    {
        var f = await Mediator.Send(new ExportGroupPricesQuery(customerGroupId), ct);
        return File(f.Content, f.ContentType, f.FileName);
    }

    /// <summary>CSV (sku, image1, image2 …) + ZIP of the images; <c>removeExisting</c> replaces current pictures.</summary>
    [HttpPost("images/import")]
    [RequestSizeLimit(ZipLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ZipLimit)]
    public async Task<ActionResult<DataBatchDto>> ImportImages(IFormFile file, IFormFile images, [FromForm] bool removeExisting, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest("A non-empty CSV file is required.");
        if (images is null || images.Length == 0) return BadRequest("A ZIP file of images is required.");
        return Ok(await Mediator.Send(new ImportImagesCommand(await ReadAsync(file, ct), file.FileName, await ReadAsync(images, ct), removeExisting), ct));
    }

    [HttpGet("google-shopping")]
    public async Task<ActionResult<GoogleShoppingSettingsDto>> GoogleShopping(CancellationToken ct) => Ok(await Mediator.Send(new GetGoogleShoppingSettingsQuery(), ct));

    [HttpPut("google-shopping")]
    public async Task<ActionResult<GoogleShoppingSettingsDto>> UpdateGoogleShopping([FromBody] UpdateGoogleShoppingSettingsCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command, ct));

    /// <summary>Rebuilds the feed now (PHP "Run"); returns the item count and when it was built.</summary>
    [HttpPost("google-shopping/run")]
    public async Task<ActionResult<object>> RunGoogleShopping(CancellationToken ct)
    {
        var feed = await Mediator.Send(new GetGoogleShoppingFeedQuery(null, $"{Request.Scheme}://{Request.Host}", Rebuild: true), ct);
        return Ok(new { itemCount = feed.ItemCount, generatedUtc = feed.GeneratedUtc });
    }

    private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        return ms.ToArray();
    }
}

/// <summary>Public product feeds.</summary>
[Route("api/storefront/feeds")]
[AllowAnonymous]
public class StorefrontFeedsController : ApiControllerBase
{
    /// <summary>The Google Shopping RSS feed under its configured file name, e.g. /api/storefront/feeds/google-shopping.xml.</summary>
    [HttpGet("{fileName}")]
    public async Task<IActionResult> Feed(string fileName, CancellationToken ct)
    {
        var feed = await Mediator.Send(new GetGoogleShoppingFeedQuery(fileName, $"{Request.Scheme}://{Request.Host}"), ct);
        return Content(feed.Xml, "application/xml; charset=utf-8");
    }
}

/// <summary>Settings → Catalog → Catalog Config.</summary>
[Route("api/admin/catalog-settings")]
[RequireModule(Modules.Settings)]
public class AdminCatalogSettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CatalogSettingsDto>> Get(CancellationToken ct) => Ok(await Mediator.Send(new GetCatalogSettingsQuery(), ct));

    [HttpPut]
    public async Task<ActionResult<CatalogSettingsDto>> Update([FromBody] UpdateCatalogSettingsCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command, ct));
}

/// <summary>Admin product-list defaults from Catalog Config (readable with Catalog access, used by the product grid).</summary>
[Route("api/admin/catalog-settings/product-list")]
[RequireModule(Modules.Catalog)]
public class AdminProductListSettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        var s = await Mediator.Send(new GetCatalogSettingsQuery(), ct);
        return Ok(new { defaultSort = s.AdminDefaultSort, defaultSortDir = s.AdminDefaultSortDir, gridFields = s.AdminGridFields });
    }
}

/// <summary>Settings → Customers → Attributes, and each customer's values.</summary>
[Route("api/admin/customer-attributes")]
[RequireModule(Modules.Customers)]
public class AdminCustomerAttributesController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CustomerAttributeDto>>> List(CancellationToken ct) => Ok(await Mediator.Send(new ListCustomerAttributesQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerAttributeDto>> Get(Guid id, CancellationToken ct) => Ok(await Mediator.Send(new GetCustomerAttributeQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<CustomerAttributeDto>> Create([FromBody] SaveCustomerAttributeCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command with { Id = null }, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerAttributeDto>> Update(Guid id, [FromBody] SaveCustomerAttributeCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command with { Id = id }, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await Mediator.Send(new DeleteCustomerAttributeCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/choices")]
    public async Task<ActionResult<CustomerAttributeDto>> AddChoice(Guid id, [FromBody] ChoiceBody body, CancellationToken ct)
        => Ok(await Mediator.Send(new SaveCustomerAttributeChoiceCommand(id, null, body.Value), ct));

    [HttpPut("{id:guid}/choices/{choiceId:guid}")]
    public async Task<ActionResult<CustomerAttributeDto>> UpdateChoice(Guid id, Guid choiceId, [FromBody] ChoiceBody body, CancellationToken ct)
        => Ok(await Mediator.Send(new SaveCustomerAttributeChoiceCommand(id, choiceId, body.Value), ct));

    [HttpDelete("{id:guid}/choices/{choiceId:guid}")]
    public async Task<ActionResult<CustomerAttributeDto>> DeleteChoice(Guid id, Guid choiceId, CancellationToken ct)
        => Ok(await Mediator.Send(new DeleteCustomerAttributeChoiceCommand(id, choiceId), ct));

    [HttpPut("{id:guid}/choices/order")]
    public async Task<ActionResult<CustomerAttributeDto>> ReorderChoices(Guid id, [FromBody] List<Guid> choiceIds, CancellationToken ct)
        => Ok(await Mediator.Send(new ReorderCustomerAttributeChoicesCommand(id, choiceIds), ct));

    [HttpGet("~/api/admin/customers/{customerId:guid}/attributes")]
    public async Task<ActionResult<List<CustomerAttributeValueDto>>> Values(Guid customerId, CancellationToken ct)
        => Ok(await Mediator.Send(new GetCustomerAttributeValuesQuery(customerId), ct));

    [HttpPut("~/api/admin/customers/{customerId:guid}/attributes")]
    public async Task<ActionResult<List<CustomerAttributeValueDto>>> SaveValues(Guid customerId, [FromBody] List<CustomerAttributeAnswer> answers, CancellationToken ct)
        => Ok(await Mediator.Send(new SaveCustomerAttributeValuesCommand(customerId, answers), ct));

    public record ChoiceBody(string Value);
}
