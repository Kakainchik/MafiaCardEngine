using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace WebServer.Model.User
{
    public interface IUserRepository
    {
        ValueTask<UserEntity?> GetUser(long id);
        Task<UserEntity?> GetUser(string username);
        Task<UserEntity?> GetUserByRefreshToken(string refreshToken);
        Task<IEnumerable<UserEntity>> GetUsers(Range range);
        Task AddUser(UserEntity user);
        Task<bool> IsUserExist(string username);
        Task UpdateUser(UserEntity user);
        Task<bool> IsNicknameExist(string nickname);
        bool IsGuestExist(string username);
        GuestEntity? AddGuest(string username);
        bool TryRemoveExpiredGuest(string username);
    }

    public class UserRepository : IUserRepository
    {
        private readonly AuthContext db;
        private readonly ConcurrentDictionary<long, GuestEntity> guests;
        private readonly ConcurrentDictionary<string, long> idByUsername;

        private long guestId = 0;

        public UserRepository(AuthContext context)
        {
            this.db = context;
            guests = new ConcurrentDictionary<long, GuestEntity>();
            idByUsername = new ConcurrentDictionary<string, long>();
        }

        public async ValueTask<UserEntity?> GetUser(long id)
        {
            return await db.Users.FindAsync(id);
        }

        public async Task<UserEntity?> GetUser(string username)
        {
            return await db.Users.SingleOrDefaultAsync(u => u.Username.Equals(username));
        }

        public async Task<UserEntity?> GetUserByRefreshToken(string refreshToken)
        {
            return await db.Users.SingleOrDefaultAsync<UserEntity>(u => u.RefreshTokens.Any(t => t.Token.Equals(refreshToken)));
        }

        public async Task<IEnumerable<UserEntity>> GetUsers(Range range)
        {
            int position = range.Start.Value;
            int limit = range.End.Value - range.Start.Value;
            return await db.Users.Skip(position)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<bool> IsUserExist(string username)
        {
            return await db.Users.AnyAsync(user => user.Username.Equals(username));
        }

        public async Task AddUser(UserEntity user)
        {
            await db.Users.AddAsync(user);
            await db.SaveChangesAsync();
        }

        public async Task UpdateUser(UserEntity user)
        {
            db.Update<UserEntity>(user);
            await db.SaveChangesAsync();
        }

        public async Task<bool> IsNicknameExist(string nickname)
        {
            return await db.Users.AnyAsync(user => user.Nickname == nickname);
        }

        public bool IsGuestExist(string username)
        {
            return idByUsername.ContainsKey(username);
        }

        public GuestEntity? AddGuest(string username)
        {
            long desiredId = Interlocked.Decrement(ref guestId);

            if(!idByUsername.TryAdd(username, desiredId))
            {
                if(idByUsername.TryGetValue(username, out long existingId)
                    && guests.TryGetValue(existingId, out var existingEntity)
                    && existingEntity.ExpiresAt <= DateTime.UtcNow)
                {
                    RemoveGuest(username, existingId);

                    if(!idByUsername.TryAdd(username, desiredId))
                        return null;
                }
                else return null;
            }

            GuestEntity entity = new GuestEntity
            {
                Id = desiredId,
                Username = username
            };
            guests[desiredId] = entity;

            return entity;
        }

        public bool TryRemoveExpiredGuest(string username)
        {
            if(idByUsername.TryGetValue(username, out long existingId)
                    && guests.TryGetValue(existingId, out var existingEntity)
                    && existingEntity.ExpiresAt <= DateTime.UtcNow)
            {
                RemoveGuest(username, existingId);
                return true;
            }
            else return false;
        }

        private void RemoveGuest(string username, long existingId)
        {
            guests.TryRemove(existingId, out _);
            idByUsername.TryRemove(username, out _);
        }
    }
}