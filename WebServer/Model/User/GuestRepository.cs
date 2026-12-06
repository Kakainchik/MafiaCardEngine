using System.Collections.Concurrent;

namespace WebServer.Model.User
{
    public interface IGuestRepository
    {
        bool IsGuestExist(string username);
        GuestEntity? GetGuest(long guestId);
        GuestEntity? AddGuest(string username);
        bool TryRemoveExpiredGuest(string username);
    }

    public class GuestRepository : IGuestRepository
    {
        private readonly ConcurrentDictionary<long, GuestEntity> guests;
        private readonly ConcurrentDictionary<string, long> guestIdByUsername;

        private long guestId = 0;

        public GuestRepository()
        {
            guests = new ConcurrentDictionary<long, GuestEntity>();
            guestIdByUsername = new ConcurrentDictionary<string, long>();
        }

        public bool IsGuestExist(string username)
        {
            return guestIdByUsername.ContainsKey(username);
        }

        public GuestEntity? GetGuest(long guestId)
        {
            if(guestId >= 0)
                return null;

            guests.TryGetValue(guestId, out var guest);
            return guest;
        }

        public GuestEntity? AddGuest(string username)
        {
            long desiredId = Interlocked.Decrement(ref guestId);

            if(!guestIdByUsername.TryAdd(username, desiredId))
            {
                if(guestIdByUsername.TryGetValue(username, out long existingId)
                    && guests.TryGetValue(existingId, out var existingEntity)
                    && existingEntity.ExpiresAt <= DateTime.UtcNow)
                {
                    RemoveGuest(username, existingId);

                    if(!guestIdByUsername.TryAdd(username, desiredId))
                        return null;
                }
                else return null;
            }

            GuestEntity entity = new GuestEntity
            {
                Id = desiredId,
                Username = username
            };
            guests.TryAdd(desiredId, entity);

            return entity;
        }

        public bool TryRemoveExpiredGuest(string username)
        {
            if(!guestIdByUsername.TryGetValue(username, out long existingId))
                return true; // Guest didn't exist

            if(guests.TryGetValue(existingId, out var existingEntity)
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
            guestIdByUsername.TryRemove(username, out _);
        }
    }
}