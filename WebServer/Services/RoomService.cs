using Microsoft.AspNetCore.SignalR;
using WebServer.Helpers;
using WebServer.Hubs;
using WebServer.Model.Game;
using WebServer.Model.Room;
using WebServer.Shared.Model;

namespace WebServer.Services
{
    public interface IRoomService
    {
        UserRoomDisplayDTO? GetUser(long userId);
        Result<IEnumerable<UserRoomDisplayDTO>> GetUsers(int roomId);
        void KickPlayer(long userId);
        UserRoomDisplayDTO? UpdatePlayerConnection(long userId, bool isConnected);
        Result<long> GetHostId(int roomId);
        bool TryGetRoomIdByPlayer(long userId, out int roomId);
        Result<bool> ToggleReady(long userId);
        Task<Result> CloseRoomAsync(int roomId);
        void ForbidJoining(int roomId);
    }

    public class RoomService : IRoomService
    {
        private readonly IRoomRepository roomRepository;
        private readonly IServiceProvider serviceProvider;
        private readonly IHubContext<RoomHub> hubContext;

        public RoomService(IRoomRepository roomRepository,
            IServiceProvider serviceProvider,
            IHubContext<RoomHub> hubContext)
        {
            this.roomRepository = roomRepository;
            this.serviceProvider = serviceProvider;
            this.hubContext = hubContext;
        }

        public UserRoomDisplayDTO? GetUser(long userId)
        {
            UserRoomDomain? user = roomRepository.GetUser(userId);

            if(user is null)
                return null;

            return new UserRoomDisplayDTO
            {
                Id = user.Id,
                Nickname = user.Nickname,
                IsReady = user.IsReady,
                IsConnected = user.IsConnected
            };
        }

        public Result<IEnumerable<UserRoomDisplayDTO>> GetUsers(int roomId)
        {
            try
            {
                IEnumerable<UserRoomDomain> users = roomRepository.GetUsers(roomId);
                IEnumerable<UserRoomDisplayDTO> dtos = users.Select(user => new UserRoomDisplayDTO
                {
                    Id = user.Id,
                    Nickname = user.Nickname,
                    IsReady = user.IsReady,
                    IsConnected = user.IsConnected
                });

                return Result<IEnumerable<UserRoomDisplayDTO>>.Success(dtos);
            }
            catch(KeyNotFoundException)
            {
                return Errors.RoomNotFound(roomId);
            }
        }

        public void KickPlayer(long userId)
        {
            roomRepository.RemoveUser(userId);
        }

        public UserRoomDisplayDTO? UpdatePlayerConnection(long userId, bool isConnected)
        {
            for(int attempt = 0; attempt < 3; attempt++)
            {
                int? roomId = roomRepository.GetRoomIdByUser(userId);
                UserRoomDomain? user = roomRepository.GetUser(userId);
                if(!roomId.HasValue || user is null)
                    return null;

                UserRoomDomain updatedUser = user with { IsConnected = isConnected };
                if(roomRepository.UpdateUser(roomId.Value, updatedUser))
                {
                    return new UserRoomDisplayDTO
                    {
                        Id = updatedUser.Id,
                        Nickname = updatedUser.Nickname,
                        IsReady = updatedUser.IsReady,
                        IsConnected = updatedUser.IsConnected
                    };
                }
            }

            return null;
        }

        public Result<long> GetHostId(int roomId)
        {
            UserRoomDomain? host = roomRepository.GetHost(roomId);

            if(host is null)
            {
                return Errors.RoomNotFound(roomId);
            }
            else
            {
                return host.Id;
            }
        }

        public bool TryGetRoomIdByPlayer(long userId, out int roomId)
        {
            int? result = roomRepository.GetRoomIdByUser(userId);
            roomId = result.GetValueOrDefault();

            return result.HasValue;
        }

        public Result<bool> ToggleReady(long userId)
        {
            UserRoomDomain? userDomain = roomRepository.GetUser(userId);

            if(userDomain is null)
            {
                return Errors.PlayerNotPresentInRoom(userId);
            }

            int? roomId = roomRepository.GetRoomIdByUser(userDomain.Id);
            if(!roomId.HasValue)
            {
                return Errors.PlayerNotPresentInRoom(userId);
            }

            UserRoomDomain updatedUser = userDomain with
            {
                IsReady = !userDomain.IsReady
            };

            bool success = roomRepository.UpdateUser(roomId.Value, updatedUser);
            if(!success)
            {
                return Errors.PlayerNotPresentInRoom(userId);
            }

            return updatedUser.IsReady;
        }


        /// <summary>
        /// Host-only: closes the room. If a game is running it is terminated early
        /// (no results are recorded). All connected members are notified.
        /// </summary>
        public async Task<Result> CloseRoomAsync(int roomId)
        {
            RoomDomain? room = roomRepository.GetRoom(roomId);
            if(room is null)
            {
                return Errors.RoomNotFound(roomId);
            }

            IGameSessionRepository sessionRepository
                = serviceProvider.GetRequiredKeyedService<IGameSessionRepository>(room.Game);
            sessionRepository.RemoveLobby(roomId);
            roomRepository.RemoveRoom(roomId);

            string groupName = HubHelper.MapGroupName(roomId);
            await hubContext.Clients.Group(groupName).SendAsync("RoomClosed", roomId);

            return Result.Success();
        }

        public void ForbidJoining(int roomId)
        {
            RoomDomain? room = roomRepository.GetRoom(roomId);
            if(room is null)
                return;

            room.AllowJoin = false;

            roomRepository.UpdateRoom(roomId, room);
        }
    }
}