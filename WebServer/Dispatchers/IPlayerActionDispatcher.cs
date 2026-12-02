using WebServer.Helpers;
using WebServer.Shared.ParanoiaCorp.Contracts;

namespace WebServer.Dispatchers
{
    public interface IPlayerActionDispatcher
    {
        Task<Result> DispatchAsync(PlayerActionRequest request);
    }
}