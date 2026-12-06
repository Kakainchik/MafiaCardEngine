using WebServer.Helpers;
using WebServer.Shared.ParanoiaCorp.Contracts;

namespace WebServer.Services.ParanoiaCorp
{
    public interface IPlayerActionHandler<in TRequest> where TRequest : PlayerActionRequest
    {
        Task<Result> HandleAsync(TRequest request);
    }
}