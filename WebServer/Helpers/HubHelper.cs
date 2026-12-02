using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Helpers
{
    internal static class HubHelper
    {
        internal static long GetCurrentUserId(this Hub hub)
        {
            string? idClaim = hub.Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if(long.TryParse(idClaim, out long id))
            {
                return id;
            }
            throw new UnauthorizedAccessException(ErrorMessages.InvalidUserClaim);
        }

        internal static string MapGroupName(int groupId) => $"group-{groupId}";
    }
}