using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.ProductReviews;

/// <summary>
/// Admin edit of a review (PHP Reviews → Edit Review): display name, rating, title, text, status (Pending / Approved /
/// Not Approved = Rejected) and the store's response. A status change is stamped as a moderation.
/// </summary>
public record UpdateProductReviewCommand(
    Guid Id,
    string ReviewerName,
    int Rating,
    string? Title,
    string Body,
    ReviewStatus Status,
    string? Reply) : IRequest<ProductReviewDto>;

public class UpdateProductReviewCommandValidator : AbstractValidator<UpdateProductReviewCommand>
{
    public UpdateProductReviewCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ReviewerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.Body).MaximumLength(4000);
        RuleFor(x => x.Reply).MaximumLength(4000);
        RuleFor(x => x.Status).IsInEnum();
    }
}

public class UpdateProductReviewCommandHandler : IRequestHandler<UpdateProductReviewCommand, ProductReviewDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ICurrentUserService _current;

    public UpdateProductReviewCommandHandler(IApplicationDbContext db, IDateTimeProvider clock, ICurrentUserService current)
    {
        _db = db;
        _clock = clock;
        _current = current;
    }

    public async Task<ProductReviewDto> Handle(UpdateProductReviewCommand request, CancellationToken ct)
    {
        var entity = await _db.ProductReviews.Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(ProductReview), request.Id);

        entity.ReviewerName = request.ReviewerName.Trim();
        entity.Rating = request.Rating;
        entity.Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
        entity.Body = (request.Body ?? string.Empty).Trim();
        entity.Reply = string.IsNullOrWhiteSpace(request.Reply) ? null : request.Reply.Trim();
        if (entity.Status != request.Status)
        {
            entity.Status = request.Status;
            entity.ModeratedOnUtc = request.Status == ReviewStatus.Pending ? null : _clock.UtcNow;
            entity.ModeratedById = request.Status == ReviewStatus.Pending ? null : _current.UserId;
        }

        await _db.SaveChangesAsync(ct);
        return ProductReviewDto.From(entity);
    }
}

/// <summary>Admin delete of a review (PHP Reviews → Delete). Soft delete: it leaves the storefront and the rating.</summary>
public record DeleteProductReviewCommand(Guid Id) : IRequest;

public class DeleteProductReviewCommandHandler : IRequestHandler<DeleteProductReviewCommand>
{
    private readonly IApplicationDbContext _db;

    public DeleteProductReviewCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteProductReviewCommand request, CancellationToken ct)
    {
        var entity = await _db.ProductReviews.FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(ProductReview), request.Id);
        _db.ProductReviews.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
