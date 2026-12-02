using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

// Layout → Widgets (PHP components_widget + components_widget_pages): page sections that render a
// component's entries through a named storefront template.

public class CmsWidgetPageDto
{
    public Guid PageId { get; set; }
    public string Location { get; set; } = CmsWidgetLocations.AfterContent;
    public string? PageTitle { get; set; }
    public string? PageSlug { get; set; }
    public string? Heading { get; set; }
    public string? Summary { get; set; }
    public string? CssClass { get; set; }
    public int DisplayOrder { get; set; }
}

public class CmsWidgetDto
{
    public Guid Id { get; set; }
    public Guid? ComponentId { get; set; }
    public string? ComponentName { get; set; }
    public string? ComponentAlias { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Summary { get; set; }
    public string? Body { get; set; }
    public string? CssClass { get; set; }
    public string? Template { get; set; }
    public bool FeaturedOnly { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? Embed { get; set; }
    public string? Styles { get; set; }
    public string? Scripts { get; set; }
    public string? OrderBy { get; set; }
    public bool OrderDescending { get; set; }
    public int Limit { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public List<CmsWidgetPageDto> Pages { get; set; } = new();

    public static CmsWidgetDto From(CMSWidget w) => new()
    {
        Id = w.Id,
        ComponentId = w.ComponentId,
        ComponentName = w.Component?.Name,
        ComponentAlias = w.Component?.Alias,
        Name = w.Name,
        Title = w.Title,
        Summary = w.Summary,
        Body = w.Body,
        CssClass = w.CssClass,
        Template = w.Template,
        FeaturedOnly = w.FeaturedOnly,
        ImageMediaId = w.ImageMediaId,
        ImageUrl = w.ImageMedia?.Url,
        ImageAlt = w.ImageAlt,
        Image2MediaId = w.Image2MediaId,
        Image2Url = w.Image2Media?.Url,
        Image2Alt = w.Image2Alt,
        Embed = w.Embed,
        Styles = w.Styles,
        Scripts = w.Scripts,
        OrderBy = w.OrderBy,
        OrderDescending = w.OrderDescending,
        Limit = w.Limit,
        DisplayOrder = w.DisplayOrder,
        IsActive = w.IsActive,
        Pages = w.Pages.Where(p => p.Page != null).OrderBy(p => p.Page!.Title).Select(p => new CmsWidgetPageDto
        {
            PageId = p.PageId,
            PageTitle = p.Page!.Title,
            PageSlug = p.Page.Slug,
            Heading = p.Heading,
            Summary = p.Summary,
            CssClass = p.CssClass,
            Location = p.Location,
            DisplayOrder = p.DisplayOrder,
        }).ToList(),
    };
}

/// <summary>Per-page placement sent when saving a widget.</summary>
public class CmsWidgetPageInput
{
    public Guid PageId { get; set; }
    public string? Location { get; set; }
    public string? Heading { get; set; }
    public string? Summary { get; set; }
    public string? CssClass { get; set; }
}

/// <summary>PHP components_widget_locations: where a widget renders on its page.</summary>
public static class CmsWidgetLocations
{
    public const string AfterContent = "after_content";
    public const string UpperBody = "upper_body";
    public const string MiddleBody = "middle_body";
    public const string LowerBody = "lower_body";

    public static readonly string[] All = { AfterContent, UpperBody, MiddleBody, LowerBody };
}

internal static class WidgetQuery
{
    public static IQueryable<CMSWidget> WithDetails(this IQueryable<CMSWidget> q) => q
        .Include(w => w.Component)
        .Include(w => w.ImageMedia).Include(w => w.Image2Media)
        .Include(w => w.Pages).ThenInclude(p => p.Page)
        .AsSplitQuery();
}

