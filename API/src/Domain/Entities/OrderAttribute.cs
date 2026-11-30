using HKPartsEcommerce.Domain.Common;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// An extra question the buyer answers at checkout (PHP parity: Order Attributes, <c>ecomm_order_custom_attribute</c>).
/// A dropdown offers its <see cref="Choices"/>; a text field / text area takes free text. The answers are stored on
/// the order as <see cref="OrderAttributeValue"/> rows and shown on the admin order, the invoice and the emails.
/// </summary>
public class OrderAttribute : AuditableEntity
{
    public const int NameMaxLength = 100;
    public const int CodeMaxLength = 100;

    public string Name { get; set; } = string.Empty;

    /// <summary>Internal code (PHP "Code"); also the email placeholder key, e.g. <c>{{orderAttribute_gift_note}}</c>.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Set when the attribute is created; PHP did not allow changing it afterwards.</summary>
    public OrderAttributeType Type { get; set; } = OrderAttributeType.TextField;

    public bool IsRequired { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<OrderAttributeChoice> Choices { get; set; } = new List<OrderAttributeChoice>();
}

/// <summary>One option of a dropdown <see cref="OrderAttribute"/> (PHP <c>ecomm_order_custom_attribute_choice</c>).</summary>
public class OrderAttributeChoice : BaseEntity
{
    public const int ValueMaxLength = 255;

    public Guid OrderAttributeId { get; set; }
    public OrderAttribute? OrderAttribute { get; set; }

    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

/// <summary>
/// The buyer's answer to one <see cref="OrderAttribute"/> on one order. The attribute name is copied at
/// placement so the order still reads correctly after the attribute is renamed.
/// </summary>
public class OrderAttributeValue : BaseEntity
{
    public const int ValueMaxLength = 2000;

    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public Guid OrderAttributeId { get; set; }
    public OrderAttribute? OrderAttribute { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
