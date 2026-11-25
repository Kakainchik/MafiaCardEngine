namespace WebServer.Model.Stats
{
    /// <summary>One finished game for one player. Plain types only, so the table is portable(SQLite / PostgreSQL).</summary>
    public class GameResultEntity
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public long UserId { get; set; }
        public long PlayedAt { get; set; }          // unix seconds, UTC
        public string RoleKey { get; set; } = "";   // final role at the end of the game
        public string Faction { get; set; } = "";   // CORPORATION / SYNDICATE / STARTUP / OUTSOURCE / SINGLES
        public int Result { get; set; }             // 1 = win, 0 = loss, 2 = draw
        public int Survived { get; set; }           // 1 = not fired at the end
        public int PlayerCount { get; set; }
    }
}
