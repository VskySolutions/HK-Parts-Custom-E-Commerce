using HKPartsEcommerce.Domain.Common;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// One Data Pump run (Tools → Data Pump → Status): an import or export, its file, counts and outcome. Ported
/// from the PHP <c>ecomm_data_batch</c> table.
/// </summary>
public class DataBatch : BaseEntity
{
    /// <summary>inventory-import | price-import | image-import | inventory-export | price-export | google-shopping …</summary>
    public string Type { get; set; } = string.Empty;

    public string? FileName { get; set; }

    public DataBatchStatus Status { get; set; } = DataBatchStatus.Running;

    public int Processed { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }

    /// <summary>Short outcome line, e.g. "412 rows, 3 errors".</summary>
    public string? Summary { get; set; }

    public string? StartedBy { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? FinishedOnUtc { get; set; }

    public ICollection<DataBatchError> Errors { get; set; } = new List<DataBatchError>();
}

/// <summary>A row-level problem recorded during a Data Pump run (PHP <c>ecomm_data_batch_error</c>).</summary>
public class DataBatchError : BaseEntity
{
    public Guid DataBatchId { get; set; }
    public DataBatch? DataBatch { get; set; }

    public int Row { get; set; }
    public string? Sku { get; set; }
    public string Message { get; set; } = string.Empty;
}
