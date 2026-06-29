using HomeSpaceApi.Models;
using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeSpaceApi.Controllers;

[ApiController]
[Route("api/favorites")]
public sealed class FavoritesController(FavoriteService favoriteService) : ControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<ListingDto>>> GetFavorites(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return userId is null ? Unauthorized() : Ok(await favoriteService.GetAsync(userId.Value, cancellationToken));
    }

    [HttpPost("{listingId}")]
    [Authorize]
    public async Task<ActionResult<ListingDto>> AddFavorite(string listingId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(listingId, out var parsedListingId))
        {
            return this.BadGuid(nameof(listingId));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await favoriteService.AddAsync(userId.Value, parsedListingId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{listingId}")]
    [Authorize]
    public async Task<IActionResult> RemoveFavorite(string listingId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(listingId, out var parsedListingId))
        {
            return this.BadGuid(nameof(listingId));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await favoriteService.RemoveAsync(userId.Value, parsedListingId, cancellationToken);
        return this.ToActionResult(result);
    }
}
