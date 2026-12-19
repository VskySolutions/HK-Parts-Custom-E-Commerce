using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.ProductReviews;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Catalog;

/// <summary>PHP ReviewController parity: any signed-in customer reviews any product once; admin edit and delete.</summary>
public class ProductReviewPhpParityTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

    private async Task<Guid> SeedCustomerUserAsync()
    {
        await using var db = NewContext();
        var user = new User { Username = "rev@test.com", Email = "rev@test.com", PasswordHash = "x", EmailVerified = true, IsActive = true,
            Customer = new Customer { FirstName = "Pat", LastName = "Buyer" } };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    private SubmitProductReviewCommandHandler Submitter(Infrastructure.Persistence.AppDbContext db, Guid userId)
        => new(db, new FakeCurrentUser { UserId = userId }, new InMemorySettingsService(), new FakeEmailEnqueuer(), new FixedClock(Now), new NoSpam());

    [Fact]
    public async Task A_customer_reviews_a_product_they_never_bought_once_under_their_display_name()
    {
        var productId = SeedProduct(p => p.ReviewsEnabled = true);
        var userId = await SeedCustomerUserAsync();

        await using (var db = NewContext())
        {
            var eligible = await new GetProductReviewEligibilityQueryHandler(db, new FakeCurrentUser { UserId = userId })
                .Handle(new GetProductReviewEligibilityQuery(productId), default);
            Assert.True(eligible.CanReview);

            var dto = await Submitter(db, userId).Handle(new SubmitProductReviewCommand(productId, 4, null, "Great part", " Range Guy "), default);
            Assert.Equal("Range Guy", dto.ReviewerName);
        }

        await using (var db = NewContext())
        {
            await Assert.ThrowsAsync<ConflictException>(() =>
                Submitter(db, userId).Handle(new SubmitProductReviewCommand(productId, 5, null, "Again"), default));
            var eligible = await new GetProductReviewEligibilityQueryHandler(db, new FakeCurrentUser { UserId = userId })
                .Handle(new GetProductReviewEligibilityQuery(productId), default);
            Assert.Equal("AlreadyReviewed", eligible.Reason);
        }

        // A second product is fine: one review per product, not per customer.
        var other = SeedProduct(p => p.ReviewsEnabled = true);
        await using (var db = NewContext())
        {
            var dto = await Submitter(db, userId).Handle(new SubmitProductReviewCommand(other, 5, "Nice", "Fits well"), default);
            Assert.Equal("Pat Buyer", dto.ReviewerName); // blank display name = the customer's name
        }
    }

    [Fact]
    public async Task Admin_edits_and_deletes_a_review()
    {
        var productId = SeedProduct(p => p.ReviewsEnabled = true);
        Guid id;
        await using (var db = NewContext())
        {
            var review = new ProductReview { ProductId = productId, Rating = 2, Body = "meh", ReviewerName = "Joe", Status = ReviewStatus.Pending };
            db.ProductReviews.Add(review);
            await db.SaveChangesAsync();
            id = review.Id;
        }

        var admin = Guid.NewGuid();
        await using (var db = NewContext())
        {
            var dto = await new UpdateProductReviewCommandHandler(db, new FixedClock(Now), new FakeCurrentUser { UserId = admin })
                .Handle(new UpdateProductReviewCommand(id, " Joe S. ", 4, " Good ", "Better than expected", ReviewStatus.Approved, " Thanks Joe! "), default);
            Assert.Equal("Joe S.", dto.ReviewerName);
            Assert.Equal(4, dto.Rating);
            Assert.Equal("Good", dto.Title);
            Assert.Equal("Approved", dto.Status);
            Assert.Equal("Thanks Joe!", dto.Reply);
            Assert.Equal(Now, dto.ModeratedOnUtc);
            Assert.Equal(admin, dto.ModeratedById);
        }

        await using (var db = NewContext())
        {
            var page = await new GetProductReviewsQueryHandler(db).Handle(new GetProductReviewsQuery(productId), default);
            Assert.Equal("Thanks Joe!", Assert.Single(page.Reviews).Reply);

            await new DeleteProductReviewCommandHandler(db).Handle(new DeleteProductReviewCommand(id), default);
        }

        await using (var db = NewContext())
        {
            Assert.False(await db.ProductReviews.AnyAsync(r => r.Id == id));
            var page = await new GetProductReviewsQueryHandler(db).Handle(new GetProductReviewsQuery(productId), default);
            Assert.Empty(page.Reviews);
        }
    }

    private sealed class NoSpam : ISpamFilter
    {
        public Task EnsureNotSpamAsync(SpamCheckRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> VerifyKeyAsync(string apiKey, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
