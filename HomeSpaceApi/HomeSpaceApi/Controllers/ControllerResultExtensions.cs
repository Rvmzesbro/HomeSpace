using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace HomeSpaceApi.Controllers;

internal static class ControllerResultExtensions
{
    public static ActionResult<T> ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result.Value);
        }

        return result.Error switch
        {
            ServiceError.Validation => controller.BadRequest(result.Message),
            ServiceError.Unauthorized => controller.Unauthorized(result.Message),
            ServiceError.Forbidden => controller.Forbid(),
            ServiceError.NotFound => controller.NotFound(result.Message),
            ServiceError.Conflict => controller.Conflict(result.Message),
            _ => controller.BadRequest(result.Message)
        };
    }

    public static IActionResult ToActionResult(this ControllerBase controller, ServiceResult result)
    {
        if (result.IsSuccess)
        {
            return controller.NoContent();
        }

        return result.Error switch
        {
            ServiceError.Validation => controller.BadRequest(result.Message),
            ServiceError.Unauthorized => controller.Unauthorized(result.Message),
            ServiceError.Forbidden => controller.Forbid(),
            ServiceError.NotFound => controller.NotFound(result.Message),
            ServiceError.Conflict => controller.Conflict(result.Message),
            _ => controller.BadRequest(result.Message)
        };
    }

    public static ActionResult BadGuid(this ControllerBase controller, string routeName)
    {
        return controller.BadRequest($"{routeName} must be a valid UUID.");
    }
}
