using HomeSpaceApi.Models;
using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeSpaceApi.Controllers;

[ApiController]
[Route("api/listings")]
public sealed class ListingsController(ListingService listingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ListingDto>>> GetListings(
        [FromQuery] string? query,
        [FromQuery] string? dealType,
        [FromQuery] string? objectType,
        [FromQuery] int? rooms,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] decimal? minArea,
        [FromQuery] decimal? maxArea,
        [FromQuery] int? minFloor,
        [FromQuery] int? maxFloor,
        [FromQuery] string? sortBy,
        CancellationToken cancellationToken)
    {
        var listingQuery = new ListingQuery(query, dealType, objectType, rooms, minPrice, maxPrice, minArea, maxArea, minFloor, maxFloor, sortBy);
        var listings = await listingService.GetAsync(listingQuery, User.GetUserId(), cancellationToken);
        return Ok(listings);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ListingDto>> GetListing(string id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var listingId))
        {
            return this.BadGuid(nameof(id));
        }

        var listing = await listingService.GetByIdAsync(listingId, User.GetUserId(), cancellationToken);
        return listing is null ? NotFound() : Ok(listing);
    }

    [HttpGet("my")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<ListingDto>>> GetMyListings(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return userId is null ? Unauthorized() : Ok(await listingService.GetMineAsync(userId.Value, cancellationToken));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ListingDto>> CreateListing(ListingUpsertRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await listingService.CreateAsync(userId.Value, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetListing), new { id = result.Value!.Id }, result.Value)
            : this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<ActionResult<ListingDto>> UpdateListing(string id, ListingUpsertRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var listingId))
        {
            return this.BadGuid(nameof(id));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await listingService.UpdateAsync(listingId, userId.Value, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteListing(string id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var listingId))
        {
            return this.BadGuid(nameof(id));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await listingService.DeleteAsync(listingId, userId.Value, cancellationToken);
        return this.ToActionResult(result);
    }
}
