using HomeSpaceApi.Models;
using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeSpaceApi.Controllers;

[ApiController]
[Route("api/profile")]
public sealed class ProfileController(ProfileService profileService) : ControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<UserProfile>> GetProfile(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var profile = await profileService.GetAsync(userId.Value, cancellationToken);
        return profile is null ? Unauthorized() : Ok(profile);
    }

    [HttpPut]
    [Authorize]
    public async Task<ActionResult<UserProfile>> UpdateProfile(ProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await profileService.UpdateAsync(userId.Value, request, cancellationToken);
        return this.ToActionResult(result);
    }
}
