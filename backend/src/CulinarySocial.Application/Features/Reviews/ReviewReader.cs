using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Reviews;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Reviews;

/// <summary>Перетворює відгуки (з Photos) на DTO: автори й фото — двома запитами на всю сторінку.</summary>
internal sealed class ReviewReader(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
{
    public async Task<IReadOnlyList<ReviewDto>> BuildAsync(IReadOnlyList<Review> reviews, CancellationToken cancellationToken)
    {
        if (reviews.Count == 0)
        {
            return [];
        }

        var authors = await LoadAuthorsAsync(reviews.Select(r => r.UserId).Distinct().ToList(), cancellationToken);
        var media = await loader.LoadMediaAsync(reviews.SelectMany(r => r.Photos).Select(p => p.MediaId).Distinct().ToList(), cancellationToken);
        var me = currentUser.UserId;

        return reviews.Select(r => new ReviewDto(
            r.Id,
            r.RecipeId,
            authors.GetValueOrDefault(r.UserId),
            r.Rating,
            r.Text,
            r.Photos.OrderBy(p => p.Order).Select(p => media.GetValueOrDefault(p.MediaId)).OfType<MediaRefDto>().ToList(),
            r.IsAuthorsChoice,
            r.AdaptationId.HasValue,
            r.AuthorReply,
            r.AuthorReplyAt,
            r.CreatedAt,
            me == r.UserId)).ToList();
    }

    public async Task<ReviewDto> BuildAsync(Guid reviewId, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.AsNoTracking().Include(r => r.Photos).FirstAsync(r => r.Id == reviewId, cancellationToken);
        return (await BuildAsync([review], cancellationToken))[0];
    }

    public Task<Dictionary<Guid, AuthorSummaryDto>> LoadAuthorsAsync(List<Guid> userIds, CancellationToken cancellationToken)
        => loader.LoadActiveAuthorsAsync(userIds, cancellationToken);
}
