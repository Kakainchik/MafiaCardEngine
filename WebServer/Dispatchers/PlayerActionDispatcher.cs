using WebServer.Helpers;
using WebServer.Services.ParanoiaCorp;
using WebServer.Shared.ParanoiaCorp.Contracts;

namespace WebServer.Dispatchers
{
    public class PlayerActionDispatcher : IPlayerActionDispatcher
    {
        private readonly IServiceProvider serviceProvider;

        public PlayerActionDispatcher(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public async Task<Result> DispatchAsync(PlayerActionRequest request)
        {
            Type handlerType = typeof(IPlayerActionHandler<>).MakeGenericType(request.GetType());
            dynamic handler = serviceProvider.GetRequiredService(handlerType);

            return await handler.HandleAsync((dynamic)request);
        }
    }
}