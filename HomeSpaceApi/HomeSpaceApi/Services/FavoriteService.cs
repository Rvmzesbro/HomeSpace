using HomeSpaceApi.Data;
using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Services;

public sealed class FavoriteService(
    HomeSpaceDbContext db,
    ListingService listingService,
    UserPresenceService presence)
{
    public async Task<IReadOnlyList<ListingDto>> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var listings = await db.Listings
            .Include(listing => listing.Owner)
            .Include(listing => listing.Images)
            .Include(listing => listing.Amenities)
            .Include(listing => listing.Favorites)
            .Where(listing => !listing.IsDeleted
                && listing.Favorites.Any(favorite => favorite.UserId == userId))
            .OrderByDescending(listing => listing.PublishedAt)
            .AsSplitQuery()
            .ToArrayAsync(cancellationToken);

        return listings
            .Select(listing => DtoMapper.ToListingDto(listing, userId, presence.IsOnline(listing.OwnerId)))
            .ToArray();
    }

    public async Task<ServiceResult<ListingDto>> AddAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var listingExists = await db.Listings.AnyAsync(listing => listing.Id == listingId && !listing.IsDeleted, cancellationToken);
        if (!listingExists)
        {
            return ServiceResult<ListingDto>.Fail(ServiceError.NotFound, "Объявление не найдено.");
        }

        var exists = await db.Favorites.AnyAsync(favorite => favorite.UserId == userId && favorite.ListingId == listingId, cancellationToken);
        if (!exists)
        {
            db.Favorites.Add(new FavoriteEntity
            {
                UserId = userId,
                ListingId = listingId,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        var listing = await listingService.GetByIdAsync(listingId, userId, cancellationToken);
        return ServiceResult<ListingDto>.Success(listing!);
    }

    public async Task<ServiceResult> RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var favorite = await db.Favorites.FirstOrDefaultAsync(
            item => item.UserId == userId && item.ListingId == listingId,
            cancellationToken);

        if (favorite is null)
        {
            return ServiceResult.Fail(ServiceError.NotFound, "Объявление не найдено в избранном.");
        }

        db.Favorites.Remove(favorite);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }
}
