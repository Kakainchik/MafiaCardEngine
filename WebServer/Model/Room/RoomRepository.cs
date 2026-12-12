using System.Collections.Concurrent;

namespace WebServer.Model.Room
{
    public interface IRoomRepository
    {
        int ObtainNextFreeId();
        IEnumerable<RoomDomain> GetRooms(Range range);
        IEnumerable<RoomDomain> GetValidRooms(Range range);
        RoomDomain? GetRoom(int roomId);
        bool IsRoomExist(int roomId);
        int? GetRoomIdByUser(long userId);
        bool AddRoom(RoomDomain domain);
        bool UpdateRoom(int roomId, RoomDomain updatedRoom);
        void RemoveRoom(int roomId);
        bool IsUserPresent(long userId);
        bool IsHostPresent(int roomId);
        void AddUserToRoom(int roomId, UserRoomDomain user);
        void RemoveUser(long userId);
        UserRoomDomain? GetHost(int roomId);
        UserRoomDomain? GetUser(long userId);
        IEnumerable<UserRoomDomain> GetUsers(int roomId);
        bool UpdateUser(int roomId, UserRoomDomain user);
        void SetMaxSeats(int roomId, int max);
    }

    public class RoomRepository : IRoomRepository
    {
        private int sharedRoomId = 0;

        // In-memory data
        private readonly ConcurrentDictionary<int, RoomDomain> rooms;
        private readonly ConcurrentDictionary<long, int> playerRoomIndex;

        public RoomRepository()
        {
            rooms = new ConcurrentDictionary<int, RoomDomain>();
            playerRoomIndex = new ConcurrentDictionary<long, int>();
        }

        public int ObtainNextFreeId()
        {
            return Interlocked.Increment(ref sharedRoomId);
        }

        public IEnumerable<RoomDomain> GetRooms(Range range)
        {
            return rooms.Take(range).Select(kvp => kvp.Value);
        }

        public IEnumerable<RoomDomain> GetValidRooms(Range range)
        {
            return rooms.Where(l => l.Value.IsValid)
                .Take(range)
                .Select(kvp => kvp.Value);
        }

        public RoomDomain? GetRoom(int roomId)
        {
            RoomDomain? domain;
            rooms.TryGetValue(roomId, out domain);
            return domain;
        }

        public bool IsRoomExist(int roomId)
        {
            return rooms.ContainsKey(roomId);
        }

        public int? GetRoomIdByUser(long userId)
        {
            if(!playerRoomIndex.TryGetValue(userId, out int roomId))
                return null;

            return roomId;
        }

        public bool AddRoom(RoomDomain domain)
        {
            if(!domain.IsValid)
                return false;

            if(!rooms.TryAdd(domain.Id, domain))
            {
                playerRoomIndex.TryRemove(domain.Host.Id, out _);
                return false;
            }

            return true;
        }

        public bool UpdateRoom(int roomId, RoomDomain updatedRoom)
        {
            if(!rooms.TryGetValue(roomId, out RoomDomain? existedRoom))
                return false;

            return rooms.TryUpdate(roomId, updatedRoom, existedRoom);
        }

        public void RemoveRoom(int roomId)
        {
            if(!rooms.TryRemove(roomId, out RoomDomain? room))
                return;

            foreach(long userId in room.Players.Keys)
            {
                playerRoomIndex.TryRemove(userId, out _);
            }
        }

        public bool IsUserPresent(long userId)
        {
            return playerRoomIndex.ContainsKey(userId);
        }

        public bool IsHostPresent(int roomId)
        {
            RoomDomain? domain;
            if(!rooms.TryGetValue(roomId, out domain))
                return false;

            return playerRoomIndex.ContainsKey(domain.Host.Id);
        }

        public void AddUserToRoom(int roomId, UserRoomDomain user)
        {
            RoomDomain? domain = GetRoom(roomId);
            if(domain is null)
                return;

            if(!playerRoomIndex.TryAdd(user.Id, roomId))
                return;

            if(!domain.Players.TryAdd(user.Id, user))
            {
                playerRoomIndex.TryRemove(user.Id, out _);
            }
        }

        public void RemoveUser(long userId)
        {
            if(!playerRoomIndex.TryRemove(userId, out int roomId))
                return;

            if(!rooms.TryGetValue(roomId, out var domain))
                return;

            domain.Players.TryRemove(userId, out _);
        }

        public UserRoomDomain? GetHost(int roomId)
        {
            RoomDomain? room;
            rooms.TryGetValue(roomId, out room);

            return room?.Host;
        }

        public UserRoomDomain? GetUser(long userId)
        {
            if(!playerRoomIndex.TryGetValue(userId, out int roomId))
                return null;

            if(!rooms.TryGetValue(roomId, out var room))
                return null;

            UserRoomDomain? user;
            room.Players.TryGetValue(userId, out user);

            return user;
        }

        public IEnumerable<UserRoomDomain> GetUsers(int roomId)
        {
            if(!rooms.TryGetValue(roomId, out var room))
                throw new KeyNotFoundException($"Room [{roomId}] doesn't exist.");

            return room.Players.Values;
        }

        public bool UpdateUser(int roomId, UserRoomDomain updatedUser)
        {
            if(!rooms.TryGetValue(roomId, out var room))
                return false;

            if(!room.Players.TryGetValue(updatedUser.Id, out var currentUser))
                return false;

            if(room.Players.TryUpdate(updatedUser.Id, updatedUser, currentUser))
                return true;

            return false;
        }

        public void SetMaxSeats(int roomId, int max)
        {
            if(!rooms.TryGetValue(roomId, out var room))
                return;

            if(max >= room.Players.Count)
            {
                room.MaxSeats = max;
            }
        }
    }
}