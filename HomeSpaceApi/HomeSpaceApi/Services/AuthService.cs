using HomeSpaceApi.Data;
using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Services;

public sealed class AuthService(HomeSpaceDbContext db, JwtTokenService jwtTokenService)
{
    public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await db.Users.AnyAsync(user => user.Email == email, cancellationToken);
        if (exists)
        {
            return ServiceResult<AuthResponse>.Fail(ServiceError.Conflict, "Пользователь с таким email уже существует.");
        }

        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = PasswordHasher.Hash(request.Password),
            Phone = request.Phone?.Trim() ?? "",
            City = string.IsNullOrWhiteSpace(request.City) ? "Москва" : request.City.Trim(),
            AvatarUrl = "",
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        var profile = DtoMapper.ToProfile(user, favoriteCount: 0, activeChats: 0);
        return ServiceResult<AuthResponse>.Success(new AuthResponse(jwtTokenService.CreateToken(user), profile));
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(item => item.Email == email, cancellationToken);
        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            return ServiceResult<AuthResponse>.Fail(ServiceError.Unauthorized, "Неверный email или пароль.");
        }

        var favoriteCount = await db.Favorites.CountAsync(favorite => favorite.UserId == user.Id, cancellationToken);
        var activeChats = await db.Chats.CountAsync(chat => chat.BuyerId == user.Id || chat.SellerId == user.Id, cancellationToken);
        var profile = DtoMapper.ToProfile(user, favoriteCount, activeChats);

        return ServiceResult<AuthResponse>.Success(new AuthResponse(jwtTokenService.CreateToken(user), profile));
    }
}
