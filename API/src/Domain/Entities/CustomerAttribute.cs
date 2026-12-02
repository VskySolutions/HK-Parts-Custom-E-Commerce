using HKPartsEcommerce.Domain.Common;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// An extra field staff fill in on a customer account (Settings → Customers → Attributes). Ported from the PHP
/// <c>ecomm_customer_custom_attribute</c> table; PHP stored answers in spare <c>custom_varchar_N</c> /
/// <c>custom_longtext_N</c> columns on the customer, here each answer is a <see cref="CustomerAttributeValue"/> row.
/// </summary>
public class CustomerAttribute : AuditableEntity
{
    public const int NameMaxLength = 100;
    public const int CodeMaxLength = 100;

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public CustomerAttributeType Type { get; set; } = CustomerAttributeType.TextField;
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CustomerAttributeChoice> Choices { get; set; } = new List<CustomerAttributeChoice>();
}

public class CustomerAttributeChoice : BaseEntity
{
    public const int ValueMaxLength = 255;

    public Guid CustomerAttributeId { get; set; }
    public CustomerAttribute? CustomerAttribute { get; set; }

    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

/// <summary>One customer's answer to one attribute.</summary>
public class CustomerAttributeValue : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public Guid CustomerAttributeId { get; set; }
    public CustomerAttribute? CustomerAttribute { get; set; }

    /// <summary>Text answers; WYSIWYG/text-area answers can be long.</summary>
    public string Value { get; set; } = string.Empty;

    public DateTime UpdatedOnUtc { get; set; }
}
