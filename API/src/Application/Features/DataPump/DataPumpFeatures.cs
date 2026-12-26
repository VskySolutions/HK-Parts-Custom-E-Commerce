using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Common.Utilities;
using HKPartsEcommerce.Application.Features.Inventory;
using HKPartsEcommerce.Application.Features.Products;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace HKPartsEcommerce.Application.Features.DataPump;

// ---------------------------------------------------------------------------------------------------------
// Tools → Data Pump (PHP parity: /echo/data/*). Imports run straight away (PHP queued them) and each run is
// recorded as a DataBatch with its row errors, shown on the Status tab. Product import/export already exist
// (Catalog → Products) and are linked from the Data Pump page.
// ---------------------------------------------------------------------------------------------------------

public static class DataBatchTypes
{
    public const string InventoryImport = "inventory-import";
    public const string InventoryExport = "inventory-export";
    public const string PriceImport = "price-import";
    public const string PriceExport = "price-export";
    public const string ImageImport = "image-import";
    public const string ProductExport = "product-export";
}

public class DataBatchDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string Status { get; set; } = string.Empty;
    public int Processed { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int ErrorCount { get; set; }
    public string? Summary { get; set; }
    public string? StartedBy { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? FinishedOnUtc { get; set; }
}

public class DataBatchErrorDto
{
    public int Row { get; set; }
    public string? Sku { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>Collects a run's outcome and writes it as one DataBatch.</summary>
internal sealed class BatchRecorder
{
    private readonly IApplicationDbContext _db;
    public DataBatch Batch { get; }

    public BatchRecorder(IApplicationDbContext db, string type, string? fileName, string? user, DateTime now)
    {
        _db = db;
        Batch = new DataBatch { Type = type, FileName = fileName, StartedBy = user, StartedOnUtc = now, Status = DataBatchStatus.Running };
    }

    public void Error(int row, string? sku, string message)
    {
        Batch.Errors.Add(new DataBatchError { Row = row, Sku = sku?.Length > 100 ? sku[..100] : sku, Message = message.Length > 1000 ? message[..1000] : message });
        Batch.Skipped++;
    }

    public async Task<DataBatchDto> FinishAsync(DateTime now, bool failed, CancellationToken ct)
    {
        Batch.Status = failed ? DataBatchStatus.Failed : DataBatchStatus.Completed;
        Batch.FinishedOnUtc = now;
        Batch.Summary = failed
            ? Batch.Errors.FirstOrDefault()?.Message
            : $"{Batch.Processed} rows read, {Batch.Updated} updated, {Batch.Errors.Count} errors";
        _db.DataBatches.Add(Batch);
        await _db.SaveChangesAsync(ct);
        return DataPumpMap.ToDto(Batch, Batch.Errors.Count);
    }
}

internal static class DataPumpMap
{
    public static DataBatchDto ToDto(DataBatch b, int errorCount) => new()
    {
        Id = b.Id, Type = b.Type, FileName = b.FileName, Status = b.Status.ToString(), Processed = b.Processed, Updated = b.Updated,
        Skipped = b.Skipped, ErrorCount = errorCount, Summary = b.Summary, StartedBy = b.StartedBy, StartedOnUtc = b.StartedOnUtc,
        FinishedOnUtc = b.FinishedOnUtc,
    };

    public static List<List<string>> ReadCsv(byte[] content)
    {
        var text = Encoding.UTF8.GetString(content).TrimStart('﻿');
        return Csv.Parse(text).Where(r => r.Any(c => !string.IsNullOrWhiteSpace(c))).ToList();
    }

    /// <summary>SKU → (product, variant) for products and variants; product SKUs win on a clash.</summary>
    public static async Task<Dictionary<string, (Guid ProductId, Guid? VariantId)>> SkuIndexAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var map = new Dictionary<string, (Guid, Guid?)>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in await db.ProductVariants.AsNoTracking().Where(v => v.Sku != null && v.Sku != "").Select(v => new { v.Sku, v.ProductId, v.Id }).ToListAsync(ct))
            map[v.Sku!.Trim()] = (v.ProductId, v.Id);
        foreach (var p in await db.Products.AsNoTracking().Where(p => p.Sku != null && p.Sku != "").Select(p => new { p.Sku, p.Id }).ToListAsync(ct))
            map[p.Sku!.Trim()] = (p.Id, null);
        return map;
    }
}

// ---- Status ----------------------------------------------------------------------------------------------

public record ListDataBatchesQuery(int Page = 1, int PageSize = 20, string? Search = null, string? SortBy = null, bool SortDescending = false, string? Type = null) : IRequest<PaginatedList<DataBatchDto>>;

public class ListDataBatchesQueryHandler : IRequestHandler<ListDataBatchesQuery, PaginatedList<DataBatchDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["startedOnUtc"] = "StartedOnUtc",
        ["type"] = "Type",
        ["fileName"] = "FileName",
        ["status"] = "Status",
        ["processed"] = "Processed",
        ["updated"] = "Updated",
        ["startedBy"] = "StartedBy",
    };

    private readonly IApplicationDbContext _db;
    public ListDataBatchesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<DataBatchDto>> Handle(ListDataBatchesQuery r, CancellationToken ct)
    {
        var q = _db.DataBatches.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(r.Type)) q = q.Where(b => b.Type == r.Type);
        if (!string.IsNullOrWhiteSpace(r.Search))
        {
            var term = r.Search.Trim();
            var hasStatus = Enum.TryParse<DataBatchStatus>(term, true, out var parsedStatus);
            q = q.Where(b =>
                (b.FileName != null && b.FileName.Contains(term)) ||
                b.Type.Contains(term) ||
                (b.StartedBy != null && b.StartedBy.Contains(term)) ||
                (b.Summary != null && b.Summary.Contains(term)) ||
                (hasStatus && b.Status == parsedStatus));
        }
        //var page = await PaginatedList<DataBatch>.CreateAsync(q.OrderByDescending(b => b.StartedOnUtc), r.Page, r.PageSize, ct);
        var ordered = q.ApplySort( r.SortBy, r.SortDescending, SortMap, defaultSort: query => query.OrderByDescending(b => b.StartedOnUtc));
        var page = await PaginatedList<DataBatch>.CreateAsync(ordered, r.Page, r.PageSize, ct);
        var ids = page.Items.Select(b => b.Id).ToList();
        var counts = await _db.DataBatchErrors.AsNoTracking().Where(e => ids.Contains(e.DataBatchId))
            .GroupBy(e => e.DataBatchId).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.C, ct);
        return new PaginatedList<DataBatchDto>(page.Items.Select(b => DataPumpMap.ToDto(b, counts.GetValueOrDefault(b.Id))).ToList(),
            page.TotalCount, page.PageNumber, page.PageSize);
    }
}

public record GetDataBatchErrorsQuery(Guid BatchId) : IRequest<List<DataBatchErrorDto>>;

public class GetDataBatchErrorsQueryHandler : IRequestHandler<GetDataBatchErrorsQuery, List<DataBatchErrorDto>>
{
    private readonly IApplicationDbContext _db;
    public GetDataBatchErrorsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<DataBatchErrorDto>> Handle(GetDataBatchErrorsQuery r, CancellationToken ct)
    {
        if (!await _db.DataBatches.AnyAsync(b => b.Id == r.BatchId, ct))
            throw new NotFoundException(nameof(DataBatch), r.BatchId);
        return await _db.DataBatchErrors.AsNoTracking().Where(e => e.DataBatchId == r.BatchId).OrderBy(e => e.Row)
            .Select(e => new DataBatchErrorDto { Row = e.Row, Sku = e.Sku, Message = e.Message }).ToListAsync(ct);
    }
}

public record DeleteDataBatchCommand(Guid Id) : IRequest;

public class DeleteDataBatchCommandHandler : IRequestHandler<DeleteDataBatchCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteDataBatchCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteDataBatchCommand r, CancellationToken ct)
    {
        var b = await _db.DataBatches.FirstOrDefaultAsync(x => x.Id == r.Id, ct);
        if (b is null) return;
        _db.DataBatches.Remove(b);
        await _db.SaveChangesAsync(ct);
    }
}

// ---- Inventory -------------------------------------------------------------------------------------------

/// <summary>
/// Inventory CSV: <c>sku, qty_in_stock[, stock_status][, store]</c> (PHP columns; "qty"/"quantity" and
/// "status" accepted too). Quantity is set (not added) at the row's store, else at <paramref name="StoreId"/>.
/// stock_status: 1 / in stock (follow the quantity — clears any override), 0 / out of stock, 2 / backordered;
/// blank leaves it unchanged.
/// Matches product SKUs and variant SKUs. Every change is written to the inventory audit log.
/// </summary>
public record ImportInventoryCommand(byte[] Content, string? FileName, Guid StoreId) : IRequest<DataBatchDto>;

public class ImportInventoryCommandHandler : IRequestHandler<ImportInventoryCommand, DataBatchDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly ICurrentUserService _user;
    private readonly IDateTimeProvider _clock;

    public ImportInventoryCommandHandler(IApplicationDbContext db, IInventoryService inventory, ICurrentUserService user, IDateTimeProvider clock)
    {
        _db = db;
        _inventory = inventory;
        _user = user;
        _clock = clock;
    }

    public async Task<DataBatchDto> Handle(ImportInventoryCommand r, CancellationToken ct)
    {
        var rec = new BatchRecorder(_db, DataBatchTypes.InventoryImport, r.FileName, _user.Email, _clock.UtcNow);
        var rows = DataPumpMap.ReadCsv(r.Content);
        if (rows.Count < 2) { rec.Error(0, null, "The file has no data rows."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        var header = rows[0].Select(h => h.Trim().ToLowerInvariant().Replace(" ", "_")).ToList();
        int Col(params string[] n) => header.FindIndex(h => n.Contains(h));
        int iSku = Col("sku"), iQty = Col("qty_in_stock", "qty", "quantity", "stock"), iStatus = Col("stock_status", "status"), iStore = Col("store", "store_name");
        if (iSku < 0 || iQty < 0) { rec.Error(1, "Header", "Required columns: sku, qty_in_stock."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        var stores = await _db.Stores.AsNoTracking().Select(s => new { s.Id, s.Name }).ToListAsync(ct);
        if (stores.All(s => s.Id != r.StoreId)) throw new NotFoundException(nameof(Store), r.StoreId);
        var single = await SingleStoreStock.StoreIdAsync(_db, ct);
        var skus = await DataPumpMap.SkuIndexAsync(_db, ct);

        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
            var sku = Cell(iSku);
            rec.Batch.Processed++;
            if (sku.Length == 0) { rec.Error(i + 1, null, "SKU is empty."); continue; }
            if (!skus.TryGetValue(sku, out var target)) { rec.Error(i + 1, sku, "Product not found."); continue; }
            if (!int.TryParse(Cell(iQty), NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty) || qty < 0)
            { rec.Error(i + 1, sku, $"Invalid inventory amount: {Cell(iQty)}"); continue; }

            var storeId = r.StoreId;
            var storeName = Cell(iStore);
            if (storeName.Length > 0)
            {
                var match = stores.FirstOrDefault(s => string.Equals(s.Name, storeName, StringComparison.OrdinalIgnoreCase));
                if (match is null) { rec.Error(i + 1, sku, $"Store not found: {storeName}"); continue; }
                storeId = match.Id;
            }

            StockStatus? status = null;
            var setStatus = false;
            var statusRaw = Cell(iStatus).ToLowerInvariant();
            if (statusRaw.Length > 0)
            {
                setStatus = true;
                switch (statusRaw)
                {
                    case "1": case "in stock": case "instock": case "auto": status = null; break; // in stock = follow the quantity
                    case "0": case "out of stock": case "outofstock": status = StockStatus.OutOfStock; break;
                    case "2": case "backordered": case "backorder": status = StockStatus.Backordered; break;
                    default: rec.Error(i + 1, sku, $"Invalid stock status: {Cell(iStatus)}"); continue;
                }
            }

            var oldQty = await _db.InventoryLevels.AsNoTracking()
                .Where(l => l.ProductId == target.ProductId && l.ProductVariantId == target.VariantId
                    && (l.StoreId == storeId || storeId == single)) // single-store mode: the primary's stock is the total
                .SumAsync(l => (int?)l.StockQuantity, ct);
            await _inventory.SetStockLevelAsync(target.ProductId, target.VariantId, storeId, qty, null, ct);
            if (setStatus && target.VariantId is null)
            {
                var product = await _db.Products.FirstAsync(p => p.Id == target.ProductId, ct);
                product.StockStatusOverride = status;
            }
            _db.InventoryAuditLogs.Add(new InventoryAuditLog
            {
                ProductId = target.ProductId, ProductVariantId = target.VariantId, StoreId = storeId, OldQty = oldQty, NewQty = qty,
                Action = InventoryAuditAction.QtyUpdate, Source = InventoryScanSource.Import, ScannedCode = sku,
                Notes = $"Data Pump inventory import{(r.FileName is null ? "" : ": " + r.FileName)}", ClientIp = _user.IpAddress,
            });
            await _db.SaveChangesAsync(ct);
            rec.Batch.Updated++;
        }

        return await rec.FinishAsync(_clock.UtcNow, false, ct);
    }
}

/// <summary>
/// Inventory CSV in the import's format: one row per product/variant per store level
/// (<c>sku, name, store, qty_in_stock, reserved, stock_status</c>); items with no level get one row, store blank.
/// </summary>
public record ExportInventoryQuery(Guid? StoreId = null) : IRequest<FileExportDto>;

public class ExportInventoryQueryHandler : IRequestHandler<ExportInventoryQuery, FileExportDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IDateTimeProvider _clock;

    public ExportInventoryQueryHandler(IApplicationDbContext db, ICurrentUserService user, IDateTimeProvider clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    public async Task<FileExportDto> Handle(ExportInventoryQuery r, CancellationToken ct)
    {
        // Single-store mode: one row per item with its total, so exporting and re-importing keeps the numbers.
        var single = await SingleStoreStock.StoreIdAsync(_db, ct);
        var merge = single is not null && (r.StoreId is null || r.StoreId == single);
        var stored = await _db.InventoryLevels.AsNoTracking()
            .Where(l => merge || r.StoreId == null || l.StoreId == r.StoreId)
            .ToListAsync(ct);
        if (merge) stored = SingleStoreStock.Merge(stored, single!.Value);
        var storeNames = await _db.Stores.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Name, ct);
        var levels = stored
            .Select(l => new { l.ProductId, l.ProductVariantId, Store = storeNames.GetValueOrDefault(l.StoreId), l.StockQuantity, l.ReservedQuantity })
            .ToList();
        var products = await _db.Products.AsNoTracking().Where(p => p.Sku != null && p.Sku != "")
            .Select(p => new { p.Id, p.Sku, p.Name, p.StockStatusOverride }).OrderBy(p => p.Sku).ToListAsync(ct);
        var variants = await _db.ProductVariants.AsNoTracking().Where(v => v.Sku != null && v.Sku != "")
            .Select(v => new { v.Id, v.ProductId, v.Sku, Name = v.Product!.Name }).ToListAsync(ct);

        static string Status(StockStatus? s) => s switch { StockStatus.OutOfStock => "0", StockStatus.Backordered => "2", _ => "1" };
        var rows = new List<string?[]>();
        foreach (var p in products)
        {
            var mine = levels.Where(l => l.ProductId == p.Id && l.ProductVariantId == null).ToList();
            if (mine.Count == 0 && r.StoreId == null) rows.Add(new[] { p.Sku, p.Name, "", "0", "0", Status(p.StockStatusOverride) });
            rows.AddRange(mine.Select(l => new[] { p.Sku, p.Name, l.Store, l.StockQuantity.ToString(), l.ReservedQuantity.ToString(), Status(p.StockStatusOverride) }));
        }
        foreach (var v in variants.OrderBy(v => v.Sku))
            rows.AddRange(levels.Where(l => l.ProductVariantId == v.Id)
                .Select(l => new[] { v.Sku, v.Name, l.Store, l.StockQuantity.ToString(), l.ReservedQuantity.ToString(), "" }));

        var csv = Csv.Write(new[] { "sku", "name", "store", "qty_in_stock", "reserved", "stock_status" }, rows);
        _db.DataBatches.Add(new DataBatch
        {
            Type = DataBatchTypes.InventoryExport, FileName = "inventory.csv", Status = DataBatchStatus.Completed, Processed = rows.Count,
            Summary = $"{rows.Count} rows exported", StartedBy = _user.Email, StartedOnUtc = _clock.UtcNow, FinishedOnUtc = _clock.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
        return new FileExportDto(Encoding.UTF8.GetBytes(csv), "text/csv", "inventory.csv");
    }
}

// ---- Group pricing ---------------------------------------------------------------------------------------

/// <summary>
/// Group price CSV (PHP Import Group Pricing): first column <c>sku</c>, then one column per customer group,
/// named exactly as the group. A number sets that group's price; an empty cell removes it. Columns named
/// "price" or "name" are ignored (so the export file can be re-imported). An unknown group name fails the run.
/// </summary>
public record ImportGroupPricesCommand(byte[] Content, string? FileName) : IRequest<DataBatchDto>;

public class ImportGroupPricesCommandHandler : IRequestHandler<ImportGroupPricesCommand, DataBatchDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IDateTimeProvider _clock;

    public ImportGroupPricesCommandHandler(IApplicationDbContext db, ICurrentUserService user, IDateTimeProvider clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    public async Task<DataBatchDto> Handle(ImportGroupPricesCommand r, CancellationToken ct)
    {
        var rec = new BatchRecorder(_db, DataBatchTypes.PriceImport, r.FileName, _user.Email, _clock.UtcNow);
        var rows = DataPumpMap.ReadCsv(r.Content);
        if (rows.Count < 2) { rec.Error(0, null, "The file has no data rows."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        var header = rows[0].Select(h => h.Trim()).ToList();
        if (!header[0].Equals("sku", StringComparison.OrdinalIgnoreCase))
        { rec.Error(1, "Header", "The first column must be sku."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        var groups = await _db.CustomerGroups.AsNoTracking().Select(g => new { g.Id, g.Name }).ToListAsync(ct);
        var columns = new Dictionary<int, Guid>();
        for (var c = 1; c < header.Count; c++)
        {
            var name = header[c];
            if (name.Length == 0 || name.Equals("price", StringComparison.OrdinalIgnoreCase) || name.Equals("name", StringComparison.OrdinalIgnoreCase)) continue;
            var g = groups.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (g is null) { rec.Error(0, "Header", $"Customer Group not found: {name}"); return await rec.FinishAsync(_clock.UtcNow, true, ct); }
            columns[c] = g.Id;
        }
        if (columns.Count == 0) { rec.Error(1, "Header", "Add at least one customer group column."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        var skus = await DataPumpMap.SkuIndexAsync(_db, ct);
        var groupIds = columns.Values.ToList();
        var existing = await _db.CustomerGroupPrices.Where(p => groupIds.Contains(p.CustomerGroupId)).ToListAsync(ct);

        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            var sku = row.ElementAtOrDefault(0)?.Trim() ?? string.Empty;
            rec.Batch.Processed++;
            if (sku.Length == 0) { rec.Error(i + 1, null, "SKU is empty."); continue; }
            if (!skus.TryGetValue(sku, out var target)) { rec.Error(i + 1, sku, "Product not found."); continue; }

            foreach (var (col, groupId) in columns)
            {
                var raw = (row.ElementAtOrDefault(col) ?? string.Empty).Trim().TrimStart('$');
                var current = existing.FirstOrDefault(p => p.CustomerGroupId == groupId && p.ProductId == target.ProductId && p.ProductVariantId == target.VariantId);
                if (raw.Length == 0)
                {
                    if (current is not null) { _db.CustomerGroupPrices.Remove(current); existing.Remove(current); rec.Batch.Updated++; }
                    continue;
                }
                if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price < 0)
                { rec.Error(i + 1, sku, $"Invalid price for {header[col]}: {raw}"); continue; }

                if (current is null)
                {
                    current = new CustomerGroupPrice { CustomerGroupId = groupId, ProductId = target.ProductId, ProductVariantId = target.VariantId, Price = price };
                    _db.CustomerGroupPrices.Add(current);
                    existing.Add(current);
                }
                else current.Price = price;
                rec.Batch.Updated++;
            }
        }

        await _db.SaveChangesAsync(ct);
        return await rec.FinishAsync(_clock.UtcNow, false, ct);
    }
}

/// <summary>Group price CSV: <c>sku, name, price</c> then one column per group (all groups, or one).</summary>
public record ExportGroupPricesQuery(Guid? CustomerGroupId = null) : IRequest<FileExportDto>;

public class ExportGroupPricesQueryHandler : IRequestHandler<ExportGroupPricesQuery, FileExportDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IDateTimeProvider _clock;

    public ExportGroupPricesQueryHandler(IApplicationDbContext db, ICurrentUserService user, IDateTimeProvider clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    public async Task<FileExportDto> Handle(ExportGroupPricesQuery r, CancellationToken ct)
    {
        var groups = await _db.CustomerGroups.AsNoTracking().Where(g => r.CustomerGroupId == null || g.Id == r.CustomerGroupId)
            .OrderBy(g => g.DisplayOrder).ThenBy(g => g.Name).Select(g => new { g.Id, g.Name }).ToListAsync(ct);
        if (r.CustomerGroupId is Guid gid && groups.Count == 0) throw new NotFoundException(nameof(CustomerGroup), gid);
        var ids = groups.Select(g => g.Id).ToList();
        var prices = await _db.CustomerGroupPrices.AsNoTracking().Where(p => ids.Contains(p.CustomerGroupId)).ToListAsync(ct);
        var products = await _db.Products.AsNoTracking().Where(p => p.Sku != null && p.Sku != "").OrderBy(p => p.Sku)
            .Select(p => new { p.Id, p.Sku, p.Name, p.Price }).ToListAsync(ct);

        var rows = products.Select(p => new[] { p.Sku, p.Name, p.Price?.ToString(CultureInfo.InvariantCulture) }
            .Concat(groups.Select(g => prices.FirstOrDefault(x => x.CustomerGroupId == g.Id && x.ProductId == p.Id && x.ProductVariantId == null)?.Price.ToString(CultureInfo.InvariantCulture)))
            .ToArray()).ToList();
        var csv = Csv.Write(new[] { "sku", "name", "price" }.Concat(groups.Select(g => g.Name)), rows);
        _db.DataBatches.Add(new DataBatch
        {
            Type = DataBatchTypes.PriceExport, FileName = "group-prices.csv", Status = DataBatchStatus.Completed, Processed = rows.Count,
            Summary = $"{rows.Count} products, {groups.Count} groups", StartedBy = _user.Email, StartedOnUtc = _clock.UtcNow, FinishedOnUtc = _clock.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
        return new FileExportDto(Encoding.UTF8.GetBytes(csv), "text/csv", "group-prices.csv");
    }
}

// ---- Images ----------------------------------------------------------------------------------------------

/// <summary>
/// Image import (PHP Import Images): a CSV <c>sku, image1, image2, …</c> naming files inside a ZIP. Each file
/// becomes a Media library item and is added to the product's pictures in column order. With
/// <paramref name="RemoveExisting"/>, the product's current pictures are removed first (media stay in the library).
/// The same file used by several rows is uploaded once.
/// </summary>
public record ImportImagesCommand(byte[] Csv, string? CsvFileName, byte[] Zip, bool RemoveExisting) : IRequest<DataBatchDto>;

public class ImportImagesCommandHandler : IRequestHandler<ImportImagesCommand, DataBatchDto>
{
    private static readonly Dictionary<string, string> Mimes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".gif"] = "image/gif", [".webp"] = "image/webp",
    };

    private readonly IApplicationDbContext _db;
    private readonly IFileStorage _storage;
    private readonly ICurrentUserService _user;
    private readonly IDateTimeProvider _clock;

    public ImportImagesCommandHandler(IApplicationDbContext db, IFileStorage storage, ICurrentUserService user, IDateTimeProvider clock)
    {
        _db = db;
        _storage = storage;
        _user = user;
        _clock = clock;
    }

    public async Task<DataBatchDto> Handle(ImportImagesCommand r, CancellationToken ct)
    {
        var rec = new BatchRecorder(_db, DataBatchTypes.ImageImport, r.CsvFileName, _user.Email, _clock.UtcNow);
        var rows = DataPumpMap.ReadCsv(r.Csv);
        if (rows.Count < 2) { rec.Error(0, null, "The file has no data rows."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }
        if (!rows[0].ElementAtOrDefault(0)?.Trim().Equals("sku", StringComparison.OrdinalIgnoreCase) ?? true)
        { rec.Error(1, "Header", "The first column must be sku."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        ZipArchive zip;
        try { zip = new ZipArchive(new MemoryStream(r.Zip, writable: false), ZipArchiveMode.Read); }
        catch (InvalidDataException) { rec.Error(0, null, "The image file is not a valid ZIP archive."); return await rec.FinishAsync(_clock.UtcNow, true, ct); }

        using (zip)
        {
            var entries = zip.Entries.Where(e => e.Length > 0)
                .GroupBy(e => Path.GetFileName(e.FullName), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var uploaded = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            var skus = await DataPumpMap.SkuIndexAsync(_db, ct);

            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                var sku = row[0].Trim();
                rec.Batch.Processed++;
                if (!skus.TryGetValue(sku, out var target)) { rec.Error(i + 1, sku, "Product not found."); continue; }
                var files = row.Skip(1).Select(f => f.Trim()).Where(f => f.Length > 0).ToList();
                if (files.Count == 0) { rec.Error(i + 1, sku, "No image file names on this row."); continue; }

                var pictures = await _db.ProductPictures.Where(p => p.ProductId == target.ProductId && p.ProductVariantId == target.VariantId).ToListAsync(ct);
                if (r.RemoveExisting)
                {
                    _db.ProductPictures.RemoveRange(pictures);
                    pictures.Clear();
                }
                var order = pictures.Count == 0 ? 0 : pictures.Max(p => p.DisplayOrder) + 1;
                var added = 0;

                foreach (var file in files)
                {
                    var name = Path.GetFileName(file);
                    if (!entries.TryGetValue(name, out var entry)) { rec.Error(i + 1, sku, $"Image not in the ZIP: {name}"); continue; }
                    var ext = Path.GetExtension(name);
                    if (!Mimes.TryGetValue(ext, out var mime)) { rec.Error(i + 1, sku, $"Unsupported image type: {name}"); continue; }

                    if (!uploaded.TryGetValue(name, out var mediaId))
                    {
                        mediaId = await UploadAsync(entry, name, mime, ct);
                        uploaded[name] = mediaId;
                    }
                    _db.ProductPictures.Add(new ProductPicture { ProductId = target.ProductId, ProductVariantId = target.VariantId, MediaId = mediaId, DisplayOrder = order++ });
                    added++;
                }

                await _db.SaveChangesAsync(ct);
                if (added > 0) rec.Batch.Updated++;
            }
        }

        return await rec.FinishAsync(_clock.UtcNow, false, ct);
    }

    private async Task<Guid> UploadAsync(ZipArchiveEntry entry, string name, string mime, CancellationToken ct)
    {
        await using var buffer = new MemoryStream();
        await using (var s = entry.Open()) await s.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        var seoBase = MediaHelpers.ToSeoFileName(name);
        var seo = seoBase;
        for (var n = 2; await _db.Media.AnyAsync(m => m.SeoFileName == seo, ct); n++) seo = $"{seoBase}-{n}";

        var reference = await _storage.UploadAsync(new FileUploadRequest
        {
            Content = buffer, FileName = seo + MediaHelpers.ExtensionForMime(mime), ContentType = mime, FolderPath = "image",
        }, ct);
        var media = new Domain.Entities.Media
        {
            OriginalFileName = name, SeoFileName = seo, AssetKey = reference.AssetKey, Url = reference.PublicUrl,
            MediaType = MediaType.Image, MimeType = mime, FileSizeBytes = buffer.Length,
        };
        _db.Media.Add(media);
        await _db.SaveChangesAsync(ct);
        return media.Id;
    }
}
