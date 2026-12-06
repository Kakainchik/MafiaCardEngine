using System.Reflection;
using WebServer.Dispatchers;

namespace WebServer.Services.ParanoiaCorp
{
    public static class PlayerActionServiceCollectionExtensions
    {
        public static IServiceCollection AddPlayerActionHandlers(this IServiceCollection services,
            Assembly assembly)
        {
            services.AddScoped<IPlayerActionDispatcher, PlayerActionDispatcher>();

            Type handlerInterfaceType = typeof(IPlayerActionHandler<>);

            var handlerTypes = assembly.GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false })
                .Select(t => new
                {
                    Implementation = t,
                    Interfaces = t.GetInterfaces()
                        .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterfaceType)
                        .ToList()
                })
                .Where(x => x.Interfaces.Count > 0);

            foreach(var item in handlerTypes)
            {
                services.AddScoped(item.Implementation);

                foreach(var serviceInterface in item.Interfaces)
                {
                    services.AddScoped(
                        serviceInterface,
                        sp => sp.GetRequiredService(item.Implementation));
                }
            }

            return services;
        }
    }
}