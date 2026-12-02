using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

// Layout → CTAs (PHP marketing_ctas + marketing_ctas_pages): call-to-action boxes placed on CMS pages.

public class CmsCtaPageRefDto
{
    public Guid PageId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class CmsCtaDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Body { get; set; }
    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? CssClass { get; set; }
    public string? Location { get; set; }
    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public List<CmsCtaPageRefDto> Pages { get; set; } = new();

    public static CmsCtaDto From(CMSCta c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Title = c.Title,
        Body = c.Body,
        Url = c.Url,
        UrlLabel = c.UrlLabel,
        UrlTarget = c.UrlTarget,
        ImageMediaId = c.ImageMediaId,
        ImageUrl = c.ImageMedia?.Url,
        ImageAlt = c.ImageAlt,
        Image2MediaId = c.Image2MediaId,
        Image2Url = c.Image2Media?.Url,
        Image2Alt = c.Image2Alt,
        CssClass = c.CssClass,
        Location = c.Location,
        ActiveAtUtc = c.ActiveAtUtc,
        ExpireAtUtc = c.ExpireAtUtc,
        DisplayOrder = c.DisplayOrder,
        IsActive = c.IsActive,
        Pages = c.Pages
            .Where(p => p.Page != null)
            .OrderBy(p => p.Page!.Title)
            .Select(p => new CmsCtaPageRefDto { PageId = p.PageId, Title = p.Page!.Title, Slug = p.Page.Slug, DisplayOrder = p.DisplayOrder })
            .ToList(),
    };
}

internal static class CtaQuery
{
    public static IQueryable<CMSCta> WithDetails(this IQueryable<CMSCta> q)
        => q.Include(c => c.ImageMedia).Include(c => c.Image2Media).Include(c => c.Pages).ThenInclude(p => p.Page).AsSplitQuery();
}

