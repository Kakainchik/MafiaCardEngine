using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Filters
{
    public sealed class UseGameContext : ServiceFilterAttribute
    {
        public UseGameContext() : base(typeof(GameRequestFilter))
        {

        }
    }

    public class GameRequestFilter : IAsyncActionFilter
    {
        private readonly GameRequestContext gameContext;

        public GameRequestFilter(GameRequestContext gameContext)
        {
            this.gameContext = gameContext;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            string? userIdClaim = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            long userId;
            if(!long.TryParse(userIdClaim, out userId))
            {
                gameContext.UserId = userId;
            }
            else
            {
                throw new UnauthorizedAccessException(ErrorMessages.InvalidUserClaim);
            }

            object? roomIdObj;
            int roomId;
            if(context.RouteData.Values.TryGetValue("roomId", out roomIdObj)
                && int.TryParse(roomIdObj?.ToString(), out roomId))
            {
                gameContext.RoomId = roomId;
            }

            await next();
        }
    }
}