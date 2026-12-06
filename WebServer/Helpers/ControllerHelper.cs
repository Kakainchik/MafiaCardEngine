using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Helpers
{
    internal static class ControllerHelper
    {
        internal static IActionResult MapError(this ControllerBase controller, Error? error)
        {
            if(error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            return error.Type switch
            {
                ErrorType.UNAUTHORIZED => controller.Unauthorized(), // Returns no description on unauthorized access
                ErrorType.NOT_FOUND => controller.NotFound(error.Description),
                ErrorType.FORBIDDEN => controller.Forbid(error.Description),
                ErrorType.VALIDATION => controller.BadRequest(error.Description),
                ErrorType.CONFLICT => controller.Conflict(error.Description),
                _ => controller.StatusCode(StatusCodes.Status500InternalServerError)
            };
        }

        internal static long GetCurrentUserId(this ControllerBase controller)
        {
            string? idClaim = controller.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(long.TryParse(idClaim, out long id))
            {
                return id;
            }
            throw new UnauthorizedAccessException(ErrorMessages.InvalidUserClaim);
        }
    }
}