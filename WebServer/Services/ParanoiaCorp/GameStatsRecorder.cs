using Microsoft.EntityFrameworkCore;
using WebServer.Model;
using WebServer.Model.Stats;

namespace WebServer.Services.ParanoiaCorp
{
    /// <summary>
    /// Stores finished-game results and builds per-player statistics.
    /// </summary>
    public class GameStatsRecorder
    {
        private readonly IServiceScopeFactory scopes;

        public GameStatsRecorder(IServiceScopeFactory scopes) => this.scopes = scopes;

        public async Task RecordAsync(IEnumerable<GameResultEntity> rows)
        {
            using IServiceScope scope = scopes.CreateScope();
            AuthContext db = scope.ServiceProvider.GetRequiredService<AuthContext>();
            db.GameResults.AddRange(rows);
            await db.SaveChangesAsync();
        }

        public async Task<object> GetStatsAsync(long userId)
        {
            using IServiceScope scope = scopes.CreateScope();
            AuthContext db = scope.ServiceProvider.GetRequiredService<AuthContext>();
            long uid =userId;
            List<GameResultEntity> rows = await db.GameResults
                .Where(r => r.UserId == uid).OrderByDescending(r => r.PlayedAt).ToListAsync();

            return new
            {
                total = rows.Count,
                wins = rows.Count(r => r.Result == 1),
                losses = rows.Count(r => r.Result == 0),
                draws = rows.Count(r => r.Result == 2),
                survived = rows.Count(r => r.Survived == 1),
                byFaction = rows.GroupBy(r => r.Faction)
                    .Select(g => new { faction = g.Key, games = g.Count(), wins = g.Count(r => r.Result == 1) })
                    .OrderByDescending(x => x.games).ToList(),
                topRoles = rows.GroupBy(r => r.RoleKey)
                    .Select(g => new { roleKey = g.Key, games = g.Count(), wins = g.Count(r => r.Result == 1) })
                    .OrderByDescending(x => x.games).Take(5).ToList(),
                recent = rows.Take(10)
                    .Select(r => new { playedAt = r.PlayedAt, roleKey = r.RoleKey, faction = r.Faction, result = r.Result, players = r.PlayerCount })
                    .ToList()
            };
        }
    }
}
