using GameLogic;

namespace WebServer.Model.Game
{
    public class PlayerDomain
    {
        public string Username { get; }
        public Player GameRepresentation { get; }

        public long Id => GameRepresentation.Id;

        public PlayerDomain(string username, Player representation)
        {
            Username = username;
            GameRepresentation = representation;
        }
    }
}