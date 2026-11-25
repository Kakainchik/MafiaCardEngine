using Microsoft.EntityFrameworkCore;
using WebServer.Model.Stats;
using WebServer.Model.User;

namespace WebServer.Model
{
    public class AuthContext : DbContext
    {
        public DbSet<UserEntity> Users { get; set; } = null!;
        public DbSet<GameResultEntity> GameResults { get; set; } = null!;

        public AuthContext(DbContextOptions options) : base(options)
        {
        }

        /// <summary>
        /// Creates the schema and applies lightweight upgrades. Must be called ONCE at startup:
        /// the context is scoped(created per request), so doing this in the constructor
        /// spammed a "sqlite_master" query into the logs on every single request.
        /// </summary>
        public void EnsureSchema()
        {
            Database.EnsureCreated();
            {
                // EnsureCreated does not alter an existing DB: add the column once(fails harmlessly if it exists).
                foreach(string ddl in new[]
                {
                    "CREATE TABLE IF NOT EXISTS \"GameResults\"(\"Id\" TEXT NOT NULL PRIMARY KEY, \"UserId\" BIGINT NOT NULL, \"PlayedAt\" BIGINT NOT NULL, \"RoleKey\" TEXT NOT NULL, \"Faction\" TEXT NOT NULL, \"Result\" INTEGER NOT NULL, \"Survived\" INTEGER NOT NULL, \"PlayerCount\" INTEGER NOT NULL)",
                    "CREATE INDEX IF NOT EXISTS \"IX_GameResults_UserId\" ON \"GameResults\"(\"UserId\")"
                })
                {
                    try { Database.ExecuteSqlRaw(ddl); } catch { }
                }
                try { Database.ExecuteSqlRaw("ALTER TABLE \"Users\" ADD COLUMN \"Nickname\" TEXT NULL"); } catch { }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<UserEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.HasIndex(e => e.Username).IsUnique();
            });
            modelBuilder.Entity<GameResultEntity>().HasIndex(e => e.UserId);
        }
    }
}
