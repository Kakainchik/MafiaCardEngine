using WebServer.Shared.Common;

namespace WebServer.Hubs
{
    public interface IGameHubRouteFactory
    {
        string GetHubUrl(GameSignature game);
    }

    public sealed class GameHubRouteFactory : IGameHubRouteFactory
    {
        private static readonly IReadOnlyDictionary<GameSignature, string> Routes =
            new Dictionary<GameSignature, string>
            {
                [GameSignature.CLASSIC_MAFIA] = "/hub/mafia",
                [GameSignature.PARANOIA_CORP] = "/hub/paranoia"
            };

        public string GetHubUrl(GameSignature game) =>
            Routes.TryGetValue(game, out string? url)
                ? url
                : throw new NotSupportedException($"Hub route for {game} is not configured.");
    }
}