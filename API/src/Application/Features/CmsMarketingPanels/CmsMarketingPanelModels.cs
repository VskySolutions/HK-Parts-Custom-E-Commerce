using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

// Layout → Marketing Panels (PHP marketing_panels): scheduled promo panels with link, images, video and a file.

public class CmsMarketingPanelDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? CssClass { get; set; }
    public string? Caption { get; set; }
    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? VideoUrl { get; set; }
    public string? Embed { get; set; }
    public Guid? UploadMediaId { get; set; }
    public string? UploadUrl { get; set; }
    public string? UploadFileName { get; set; }
    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }

    public static CmsMarketingPanelDto From(CMSMarketingPanel p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        CssClass = p.CssClass,
        Caption = p.Caption,
        Url = p.Url,
        UrlLabel = p.UrlLabel,
        UrlTarget = p.UrlTarget,
        ImageMediaId = p.ImageMediaId,
        ImageUrl = p.ImageMedia?.Url,
        ImageAlt = p.ImageAlt,
        Image2MediaId = p.Image2MediaId,
        Image2Url = p.Image2Media?.Url,
        Image2Alt = p.Image2Alt,
        VideoUrl = p.VideoUrl,
        Embed = p.Embed,
        UploadMediaId = p.UploadMediaId,
        UploadUrl = p.UploadMedia?.Url,
        UploadFileName = p.UploadMedia?.OriginalFileName,
        ActiveAtUtc = p.ActiveAtUtc,
        ExpireAtUtc = p.ExpireAtUtc,
        DisplayOrder = p.DisplayOrder,
        IsActive = p.IsActive,
    };
}

internal static class PanelQuery
{
    public static IQueryable<CMSMarketingPanel> WithMedia(this IQueryable<CMSMarketingPanel> q)
        => q.Include(p => p.ImageMedia).Include(p => p.Image2Media).Include(p => p.UploadMedia);
}

