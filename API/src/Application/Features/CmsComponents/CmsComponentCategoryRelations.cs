using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>
/// A category's relations (PHP components/category-related): the pages, the other categories of the component and
/// the entries of each component ticked under Manage Components → Associations → Category relations. Which sections
/// exist comes from the component: "Related to Pages?" (ctgPages), "Related to Categories?" (ctgCategory) and the
/// related components. The component itself among them means its own entries in this category (entry ↔ category).
/// </summary>
public class CmsCategoryRelationsDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool PagesEnabled { get; set; }
    public bool CategoriesEnabled { get; set; }
    public List<Guid> PageIds { get; set; } = new();
    public List<Guid> CategoryIds { get; set; } = new();
    /// <summary>The other categories of the component (choices for <see cref="CategoryIds"/>).</summary>
    public List<CmsLinkRefDto> CategoryOptions { get; set; } = new();
    public List<CmsCategoryRelatedComponentDto> Components { get; set; } = new();
}

public class CmsCategoryRelatedComponentDto
{
    public Guid ComponentId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>True for the category's own component: the ticks are its entries in this category.</summary>
    public bool IsSelf { get; set; }
    public List<Guid> EntryIds { get; set; } = new();
    public List<CmsLinkRefDto> EntryOptions { get; set; } = new();
}

public record CmsCategoryRelatedEntriesInput(Guid ComponentId, List<Guid>? EntryIds);

public record GetCmsCategoryRelationsQuery(Guid ComponentId, Guid CategoryId) : IRequest<CmsCategoryRelationsDto>;

public record SaveCmsCategoryRelationsCommand(
    Guid ComponentId,
    Guid CategoryId,
    List<Guid>? PageIds = null,
    List<Guid>? CategoryIds = null,
    List<CmsCategoryRelatedEntriesInput>? Components = null) : IRequest<CmsCategoryRelationsDto>;

internal static class CmsCategoryRelationTools
{
    public static async Task<(CMSComponent Component, CMSComponentCategory Category)> LoadAsync(IApplicationDbContext db, Guid componentId, Guid categoryId, CancellationToken ct)
    {
        var component = await db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(c => c.Id == componentId, ct)
            ?? throw new NotFoundException(nameof(CMSComponent), componentId);
        var category = await db.CMSComponentCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId && c.ComponentId == componentId, ct)
            ?? throw new NotFoundException(nameof(CMSComponentCategory), categoryId);
        return (component, category);
    }

    /// <summary>The components whose entries can be related, in the order ticked (existing, not deleted).</summary>
    public static async Task<List<CMSComponent>> RelatedComponentsAsync(IApplicationDbContext db, CMSComponent component, CancellationToken ct)
    {
        var ids = CmsRelatedComponents.ParseIds(component.CategoryRelatedComponentsJson);
        if (ids.Count == 0) return new();
        var rows = await db.CMSComponents.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        return ids.Select(id => rows.FirstOrDefault(r => r.Id == id)).Where(r => r is not null).Select(r => r!).ToList();
    }

    public static bool Enabled(CMSComponent c, string key) => CmsComponentFields.Parse(c.FieldsJson).Any(f => f.Key == key && f.Enabled);
}

public class GetCmsCategoryRelationsQueryHandler : IRequestHandler<GetCmsCategoryRelationsQuery, CmsCategoryRelationsDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsCategoryRelationsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsCategoryRelationsDto> Handle(GetCmsCategoryRelationsQuery r, CancellationToken ct)
    {
        var (component, category) = await CmsCategoryRelationTools.LoadAsync(_db, r.ComponentId, r.CategoryId, ct);
        var rels = await _db.CMSComponentCategoryRelations.AsNoTracking()
            .Where(x => x.CategoryId == category.Id).OrderBy(x => x.DisplayOrder).ToListAsync(ct);

        var dto = new CmsCategoryRelationsDto
        {
            CategoryId = category.Id,
            CategoryName = category.Name,
            PagesEnabled = CmsCategoryRelationTools.Enabled(component, "ctgPages"),
            CategoriesEnabled = CmsCategoryRelationTools.Enabled(component, "ctgCategory"),
        };

        var pageIds = rels.Where(x => x.Kind == CMSComponentCategoryRelation.KindPage).Select(x => x.TargetId).ToList();
        dto.PageIds = await _db.CMSPages.AsNoTracking().Where(p => pageIds.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);

        dto.CategoryOptions = await _db.CMSComponentCategories.AsNoTracking()
            .Where(c => c.ComponentId == component.Id && c.Id != category.Id)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CmsLinkRefDto { Id = c.Id, Name = c.Name, Slug = c.Slug }).ToListAsync(ct);
        var optionIds = dto.CategoryOptions.Select(o => o.Id).ToHashSet();
        dto.CategoryIds = rels.Where(x => x.Kind == CMSComponentCategoryRelation.KindCategory && optionIds.Contains(x.TargetId)).Select(x => x.TargetId).ToList();

        foreach (var c in await CmsCategoryRelationTools.RelatedComponentsAsync(_db, component, ct))
        {
            var options = await _db.CMSComponentEntries.AsNoTracking().Where(e => e.ComponentId == c.Id)
                .OrderBy(e => e.DisplayOrder).ThenBy(e => e.Name)
                .Select(e => new CmsLinkRefDto { Id = e.Id, Name = e.Name, Slug = e.Slug }).ToListAsync(ct);
            var isSelf = c.Id == component.Id;
            List<Guid> ticked;
            if (isSelf)
            {
                ticked = await _db.CMSComponentEntryComponentCategories.AsNoTracking()
                    .Where(x => x.CategoryId == category.Id).OrderBy(x => x.SortInCategory).Select(x => x.EntryId).ToListAsync(ct);
            }
            else
            {
                var ids = options.Select(o => o.Id).ToHashSet();
                ticked = rels.Where(x => x.Kind == CMSComponentCategoryRelation.KindEntry && ids.Contains(x.TargetId)).Select(x => x.TargetId).ToList();
            }
            dto.Components.Add(new CmsCategoryRelatedComponentDto { ComponentId = c.Id, Name = c.Name, IsSelf = isSelf, EntryIds = ticked, EntryOptions = options });
        }
        return dto;
    }
}

public class SaveCmsCategoryRelationsCommandHandler : IRequestHandler<SaveCmsCategoryRelationsCommand, CmsCategoryRelationsDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsCategoryRelationsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsCategoryRelationsDto> Handle(SaveCmsCategoryRelationsCommand r, CancellationToken ct)
    {
        var (component, category) = await CmsCategoryRelationTools.LoadAsync(_db, r.ComponentId, r.CategoryId, ct);
        var rels = await _db.CMSComponentCategoryRelations.Where(x => x.CategoryId == category.Id).ToListAsync(ct);

        if (r.PageIds is not null)
        {
            var wanted = r.PageIds.Distinct().ToList();
            var valid = await _db.CMSPages.Where(p => wanted.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);
            Sync(rels, category.Id, CMSComponentCategoryRelation.KindPage, wanted.Where(valid.Contains).ToList());
        }
        if (r.CategoryIds is not null)
        {
            var wanted = r.CategoryIds.Where(id => id != category.Id).Distinct().ToList();
            var valid = await _db.CMSComponentCategories.Where(c => wanted.Contains(c.Id) && c.ComponentId == component.Id).Select(c => c.Id).ToListAsync(ct);
            Sync(rels, category.Id, CMSComponentCategoryRelation.KindCategory, wanted.Where(valid.Contains).ToList());
        }
        if (r.Components is not null)
        {
            var related = await CmsCategoryRelationTools.RelatedComponentsAsync(_db, component, ct);
            // Entries of other related components: one "entry" relation set across them (each entry belongs to one component).
            var otherIds = related.Where(c => c.Id != component.Id).Select(c => c.Id).ToList();
            var keepOther = new List<Guid>();
            foreach (var input in r.Components.Where(i => otherIds.Contains(i.ComponentId)))
            {
                var wanted = (input.EntryIds ?? new()).Distinct().ToList();
                var valid = await _db.CMSComponentEntries.Where(e => wanted.Contains(e.Id) && e.ComponentId == input.ComponentId).Select(e => e.Id).ToListAsync(ct);
                keepOther.AddRange(wanted.Where(valid.Contains));
            }
            // Components left out of the request keep their current ticks.
            var sentIds = r.Components.Select(i => i.ComponentId).ToHashSet();
            var untouched = rels.Where(x => x.Kind == CMSComponentCategoryRelation.KindEntry).Select(x => x.TargetId).ToList();
            var untouchedValid = await _db.CMSComponentEntries.Where(e => untouched.Contains(e.Id) && !sentIds.Contains(e.ComponentId)).Select(e => e.Id).ToListAsync(ct);
            Sync(rels, category.Id, CMSComponentCategoryRelation.KindEntry, keepOther.Concat(untouchedValid).Distinct().ToList());

            // The component itself: its entries in this category are the ordinary entry ↔ category links (PHP item_type 'category').
            var self = r.Components.FirstOrDefault(i => i.ComponentId == component.Id);
            if (self is not null && related.Any(c => c.Id == component.Id))
                await SyncOwnEntriesAsync(component.Id, category.Id, (self.EntryIds ?? new()).Distinct().ToList(), ct);
        }

        await _db.SaveChangesAsync(ct);
        return await new GetCmsCategoryRelationsQueryHandler(_db).Handle(new GetCmsCategoryRelationsQuery(component.Id, category.Id), ct);
    }

    private void Sync(List<CMSComponentCategoryRelation> rels, Guid categoryId, string kind, List<Guid> ordered)
    {
        foreach (var x in rels.Where(x => x.Kind == kind && !ordered.Contains(x.TargetId)).ToList())
        {
            _db.CMSComponentCategoryRelations.Remove(x);
            rels.Remove(x);
        }
        for (var i = 0; i < ordered.Count; i++)
        {
            var row = rels.FirstOrDefault(x => x.Kind == kind && x.TargetId == ordered[i]);
            if (row is null)
            {
                row = new CMSComponentCategoryRelation { CategoryId = categoryId, Kind = kind, TargetId = ordered[i] };
                _db.CMSComponentCategoryRelations.Add(row);
                rels.Add(row);
            }
            row.DisplayOrder = i;
        }
    }

    private async Task SyncOwnEntriesAsync(Guid componentId, Guid categoryId, List<Guid> wanted, CancellationToken ct)
    {
        var valid = await _db.CMSComponentEntries.Where(e => wanted.Contains(e.Id) && e.ComponentId == componentId).Select(e => e.Id).ToListAsync(ct);
        var links = await _db.CMSComponentEntryComponentCategories.Where(x => x.CategoryId == categoryId).ToListAsync(ct);
        var removed = links.Where(x => !valid.Contains(x.EntryId)).ToList();
        _db.CMSComponentEntryComponentCategories.RemoveRange(removed);

        var next = links.Count == 0 ? 0 : links.Max(x => x.SortInCategory) + 1;
        foreach (var entryId in valid.Where(id => links.All(x => x.EntryId != id)))
            _db.CMSComponentEntryComponentCategories.Add(new CMSComponentEntryComponentCategory { EntryId = entryId, CategoryId = categoryId, SortInCategory = next++ });

        // Entries whose main category changes: one that lost this category takes its next one; one with none takes this.
        var touched = removed.Select(x => x.EntryId).Concat(valid).Distinct().ToList();
        var entries = await _db.CMSComponentEntries.Include(e => e.ComponentCategories).Where(e => touched.Contains(e.Id)).ToListAsync(ct);
        foreach (var e in entries)
        {
            var remaining = e.ComponentCategories.Where(c => c.CategoryId != categoryId || valid.Contains(e.Id))
                .OrderBy(c => c.SortInEntry).Select(c => (Guid?)c.CategoryId).ToList();
            if (valid.Contains(e.Id) && e.CategoryId is null) e.CategoryId = categoryId;
            else if (!valid.Contains(e.Id) && e.CategoryId == categoryId) e.CategoryId = remaining.FirstOrDefault();
        }
    }
}
