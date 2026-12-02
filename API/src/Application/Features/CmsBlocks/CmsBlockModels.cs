using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsBlocks;

// Layout → Blocks (PHP content_blocks): reusable HTML snippets fetched by alias.

public class CmsBlockDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Alias { get; set; } = string.Empty;
    public string? Body { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public bool IsActive { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    public static CmsBlockDto From(CMSContentBlock b) => new()
    {
        Id = b.Id,
        Name = b.Name,
        Alias = b.Alias,
        Body = b.Body,
        ImageMediaId = b.ImageMediaId,
        ImageUrl = b.ImageMedia?.Url,
        ImageAlt = b.ImageAlt,
        IsActive = b.IsActive,
        UpdatedOnUtc = b.UpdatedOnUtc,
    };
}

public class CmsBlockPublicDto
{
    public string Alias { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Body { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
}

