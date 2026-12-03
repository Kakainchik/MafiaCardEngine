using Microsoft.EntityFrameworkCore;
using WebServer.Model.User;

namespace WebServer.Model
{
    public class AuthContext : DbContext
    {
        public DbSet<UserEntity> Users { get; set; } = null!;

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
        }
    }
}
