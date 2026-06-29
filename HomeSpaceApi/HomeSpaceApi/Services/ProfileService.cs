using HomeSpaceApi.Data;
using HomeSpaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Services;

public sealed class ProfileService(HomeSpaceDbContext db)
{
    public async Task<UserProfile?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var favoriteCount = await db.Favorites.CountAsync(favorite => favorite.UserId == userId, cancellationToken);
        var activeChats = await db.Chats.CountAsync(chat => chat.BuyerId == userId || chat.SellerId == userId, cancellationToken);
        return DtoMapper.ToProfile(user, favoriteCount, activeChats);
    }

    public async Task<ServiceResult<UserProfile>> UpdateAsync(Guid userId, ProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserProfile>.Fail(ServiceError.Unauthorized, "Пользователь не найден.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var emailExists = await db.Users.AnyAsync(item => item.Id != userId && item.Email == email, cancellationToken);
        if (emailExists)
        {
            return ServiceResult<UserProfile>.Fail(ServiceError.Conflict, "Этот email уже занят.");
        }

        user.FullName = request.FullName.Trim();
        user.City = request.City.Trim();
        user.Phone = request.Phone.Trim();
        user.Email = email;
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl))
        {
            user.AvatarUrl = request.AvatarUrl.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);
        var profile = await GetAsync(userId, cancellationToken);
        return ServiceResult<UserProfile>.Success(profile!);
    }
}
