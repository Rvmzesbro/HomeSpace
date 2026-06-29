using HomeSpaceApi.Data;
using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Services;

public sealed class ListingService(HomeSpaceDbContext db, UserPresenceService presence)
{
    public async Task<IReadOnlyList<ListingDto>> GetAsync(ListingQuery query, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var listings = QueryWithIncludes().Where(listing => !listing.IsDeleted);

        if (currentUserId is not null)
        {
            listings = listings.Where(listing => listing.OwnerId != currentUserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Query))
        {
            var pattern = $"%{query.Query.Trim()}%";
            listings = listings.Where(listing =>
                EF.Functions.ILike(listing.City, pattern)
                || EF.Functions.ILike(listing.Address, pattern)
                || EF.Functions.ILike(listing.District, pattern)
                || EF.Functions.ILike(listing.MetroStation, pattern)
                || EF.Functions.ILike(listing.Title, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.DealType))
        {
            var dealType = query.DealType.Trim().ToLowerInvariant();
            listings = listings.Where(listing => listing.DealType == dealType);
        }

        if (!string.IsNullOrWhiteSpace(query.ObjectType))
        {
            var objectType = query.ObjectType.Trim().ToLowerInvariant();
            listings = listings.Where(listing => listing.ObjectType == objectType);
        }

        if (query.Rooms is not null)
        {
            listings = listings.Where(listing => listing.Rooms == query.Rooms);
        }

        if (query.MinPrice is not null)
        {
            listings = listings.Where(listing => listing.Price >= query.MinPrice);
        }

        if (query.MaxPrice is not null)
        {
            listings = listings.Where(listing => listing.Price <= query.MaxPrice);
        }

        if (query.MinArea is not null)
        {
            listings = listings.Where(listing => listing.Area >= query.MinArea);
        }

        if (query.MaxArea is not null)
        {
            listings = listings.Where(listing => listing.Area <= query.MaxArea);
        }

        if (query.MinFloor is not null)
        {
            listings = listings.Where(listing => listing.Floor >= query.MinFloor);
        }

        if (query.MaxFloor is not null)
        {
            listings = listings.Where(listing => listing.Floor <= query.MaxFloor);
        }

        listings = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "price_asc" => listings.OrderBy(listing => listing.Price),
            "price_desc" => listings.OrderByDescending(listing => listing.Price),
            "date_asc" => listings.OrderBy(listing => listing.PublishedAt),
            _ => listings.OrderByDescending(listing => listing.PublishedAt)
        };

        var result = await listings.AsSplitQuery().ToArrayAsync(cancellationToken);
        return result
            .Select(listing => DtoMapper.ToListingDto(listing, currentUserId, presence.IsOnline(listing.OwnerId)))
            .ToArray();
    }

    public async Task<ListingDto?> GetByIdAsync(Guid listingId, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var listing = await QueryWithIncludes()
            .AsSplitQuery()
            .FirstOrDefaultAsync(item => item.Id == listingId && !item.IsDeleted, cancellationToken);

        return listing is null
            ? null
            : DtoMapper.ToListingDto(listing, currentUserId, presence.IsOnline(listing.OwnerId));
    }

    public async Task<IReadOnlyList<ListingDto>> GetMineAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var listings = await QueryWithIncludes()
            .Where(listing => listing.OwnerId == ownerId && !listing.IsDeleted)
            .OrderByDescending(listing => listing.PublishedAt)
            .AsSplitQuery()
            .ToArrayAsync(cancellationToken);

        return listings
            .Select(listing => DtoMapper.ToListingDto(listing, ownerId, presence.IsOnline(listing.OwnerId)))
            .ToArray();
    }

    public async Task<ServiceResult<ListingDto>> CreateAsync(Guid ownerId, ListingUpsertRequest request, CancellationToken cancellationToken)
    {
        var validationError = ValidateRequest(request);
        if (validationError is not null)
        {
            return ServiceResult<ListingDto>.Fail(ServiceError.Validation, validationError);
        }

        var ownerExists = await db.Users.AnyAsync(user => user.Id == ownerId, cancellationToken);
        if (!ownerExists)
        {
            return ServiceResult<ListingDto>.Fail(ServiceError.Unauthorized, "Пользователь не найден.");
        }

        var now = DateTimeOffset.UtcNow;
        var listing = new ListingEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PublishedAt = now,
            UpdatedAt = now
        };

        ApplyRequest(listing, request);
        db.Listings.Add(listing);
        await db.SaveChangesAsync(cancellationToken);

        var dto = await GetByIdAsync(listing.Id, ownerId, cancellationToken);
        return ServiceResult<ListingDto>.Success(dto!);
    }

    public async Task<ServiceResult<ListingDto>> UpdateAsync(Guid listingId, Guid ownerId, ListingUpsertRequest request, CancellationToken cancellationToken)
    {
        var validationError = ValidateRequest(request);
        if (validationError is not null)
        {
            return ServiceResult<ListingDto>.Fail(ServiceError.Validation, validationError);
        }

        var listing = await db.Listings
            .FirstOrDefaultAsync(item => item.Id == listingId && !item.IsDeleted, cancellationToken);

        if (listing is null)
        {
            return ServiceResult<ListingDto>.Fail(ServiceError.NotFound, "Объявление не найдено.");
        }

        if (listing.OwnerId != ownerId)
        {
            return ServiceResult<ListingDto>.Fail(ServiceError.Forbidden, "Можно редактировать только свои объявления.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.ListingImages
            .Where(image => image.ListingId == listing.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await db.ListingAmenities
            .Where(amenity => amenity.ListingId == listing.Id)
            .ExecuteDeleteAsync(cancellationToken);

        listing.UpdatedAt = DateTimeOffset.UtcNow;
        ApplyScalarRequest(listing, request);
        db.ListingImages.AddRange(BuildImageEntities(listing.Id, request));
        db.ListingAmenities.AddRange(BuildAmenityEntities(listing.Id, request));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var dto = await GetByIdAsync(listing.Id, ownerId, cancellationToken);
        return ServiceResult<ListingDto>.Success(dto!);
    }

    public async Task<ServiceResult> DeleteAsync(Guid listingId, Guid ownerId, CancellationToken cancellationToken)
    {
        var listing = await db.Listings.FirstOrDefaultAsync(item => item.Id == listingId && !item.IsDeleted, cancellationToken);
        if (listing is null)
        {
            return ServiceResult.Fail(ServiceError.NotFound, "Объявление не найдено.");
        }

        if (listing.OwnerId != ownerId)
        {
            return ServiceResult.Fail(ServiceError.Forbidden, "Можно удалять только свои объявления.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Chats
            .Where(chat => chat.ListingId == listing.Id)
            .ExecuteDeleteAsync(cancellationToken);

        listing.IsDeleted = true;
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private IQueryable<ListingEntity> QueryWithIncludes()
    {
        return db.Listings
            .Include(listing => listing.Owner)
            .Include(listing => listing.Images)
            .Include(listing => listing.Amenities)
            .Include(listing => listing.Favorites);
    }

    private static string? ValidateRequest(ListingUpsertRequest request)
    {
        if (request.Floor > request.TotalFloors)
        {
            return "Этаж не может быть больше общего количества этажей.";
        }

        var dealType = request.DealType.Trim().ToLowerInvariant();
        if (dealType is not ("buy" or "rent"))
        {
            return "Тип сделки должен быть buy или rent.";
        }

        return null;
    }

    private static void ApplyRequest(ListingEntity listing, ListingUpsertRequest request)
    {
        ApplyScalarRequest(listing, request);
        listing.Images = BuildImageEntities(listing.Id, request);
        listing.Amenities = BuildAmenityEntities(listing.Id, request);
    }

    private static void ApplyScalarRequest(ListingEntity listing, ListingUpsertRequest request)
    {
        listing.DealType = request.DealType.Trim().ToLowerInvariant();
        listing.ObjectType = request.ObjectType.Trim().ToLowerInvariant();
        listing.Title = request.Title.Trim();
        listing.City = request.City.Trim();
        listing.Address = request.Address.Trim();
        listing.District = request.District.Trim();
        listing.MetroStation = request.MetroStation.Trim();
        listing.MetroMinutes = request.MetroMinutes;
        listing.Price = request.Price;
        listing.Rooms = request.Rooms;
        listing.Area = request.Area;
        listing.Floor = request.Floor;
        listing.TotalFloors = request.TotalFloors;
        listing.YearBuilt = request.YearBuilt;
        listing.Description = request.Description.Trim();
        listing.Latitude = request.Latitude;
        listing.Longitude = request.Longitude;
    }

    private static ListingImageEntity[] BuildImageEntities(Guid listingId, ListingUpsertRequest request)
    {
        var imageUrls = request.ImageUrls?
            .Select(url => url.Trim())
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (imageUrls is not { Length: > 0 })
        {
            return [];
        }

        return imageUrls.Select((url, index) => new ListingImageEntity
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            ImageUrl = url,
            SortOrder = index
        }).ToArray();
    }

    private static ListingAmenityEntity[] BuildAmenityEntities(Guid listingId, ListingUpsertRequest request)
    {
        return (request.Amenities ?? [])
            .Select(name => name.Trim())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => new ListingAmenityEntity
            {
                Id = Guid.NewGuid(),
                ListingId = listingId,
                Name = name
            })
            .ToArray();
    }
}
