using WebServer.Helpers;
using WebServer.Model.Game;
using WebServer.Model.Room;
using WebServer.Model.User;
using WebServer.Resources;
using WebServer.Shared;
using WebServer.Shared.Contracts;
using WebServer.Shared.Model;

namespace WebServer.Services
{
    public interface IHallService
    {
        IEnumerable<HallRoomDTO> GetRooms(int page, bool onlyValid);
        Result<HallRoomDTO> GetRoom(int roomId);
        Task<Result<HallRoomDTO>> CreateRoom(long userId, CreateRoomRequest request);
        Task<Result<GameSignature>> JoinRoom(long userId, int roomId);
    }

    public class HallService : IHallService
    {
        private const int PAGE_SIZE = 100;

        private readonly IRoomRepository roomRepository;
        private readonly IUserRepository userRepository;
        private readonly IGuestRepository guestRepository;
        private readonly IServiceProvider serviceProvider;

        public HallService(IRoomRepository roomRepository,
            IUserRepository userRepository,
            IGuestRepository guestRepository,
            IServiceProvider serviceProvider)
        {
            this.roomRepository = roomRepository;
            this.userRepository = userRepository;
            this.guestRepository = guestRepository;
            this.serviceProvider = serviceProvider;
        }

        public IEnumerable<HallRoomDTO> GetRooms(int page, bool onlyValid = true)
        {
            page = Math.Abs(page);
            int offset = PAGE_SIZE * (page - 1);
            Range listRange = offset..(offset + PAGE_SIZE);

            IEnumerable<RoomDomain> domains;
            if(onlyValid)
            {
                domains = roomRepository.GetValidRooms(listRange);
            }
            else
            {
                domains = roomRepository.GetRooms(listRange);
            }

            return domains.Select(domain =>
            {
                HostRoomDisplayDTO hostDto = new HostRoomDisplayDTO
                {
                    Id = domain.Host.Id,
                    Nickname = domain.Host.Nickname
                };

                return new HallRoomDTO
                {
                    Id = domain.Id,
                    AllowJoin = domain.AllowJoin,
                    Host = hostDto,
                    Game = domain.Game,
                    Title = domain.Title,
                    Description = domain.Description,
                    Fullness = domain.Fullness,
                    MaxSeats = domain.MaxSeats
                };
            });
        }

        public Result<HallRoomDTO> GetRoom(int roomId)
        {
            RoomDomain? domain = roomRepository.GetRoom(roomId);
            if(domain is null)
            {
                return Errors.RoomNotFound(roomId);
            }

            HostRoomDisplayDTO hostDto = new HostRoomDisplayDTO
            {
                Id = domain.Host.Id,
                Nickname = domain.Host.Nickname
            };

            return new HallRoomDTO
            {
                Id = domain.Id,
                AllowJoin = domain.AllowJoin,
                Host = hostDto,
                Game = domain.Game,
                Title = domain.Title,
                Description = domain.Description,
                Fullness = domain.Fullness,
                MaxSeats = domain.MaxSeats
            };
        }

        public async Task<Result<HallRoomDTO>> CreateRoom(long userId, CreateRoomRequest request)
        {
            UserEntity? user = await userRepository.GetUser(userId);
            if(user is null)
            {
                return Errors.Unauthorized();
            }

            UserRoomDomain hostDomain = new UserRoomDomain
            {
                Id = userId,
                Nickname = user.Nickname,
                IsReady = true
            };
            RoomDomain domain = new RoomDomain(roomRepository.ObtainNextFreeId(),
                hostDomain,
                request.Game,
                request.Title,
                request.Description,
                request.MaxSeats);
            bool success = roomRepository.AddRoom(domain);

            if(!success)
            {
                return new Error(ErrorType.CONFLICT, ServerErrors.DublicateRoomError);
            }

            IGameSessionRepository repo = serviceProvider.GetRequiredKeyedService<IGameSessionRepository>(domain.Game);
            repo.CreateLobby(domain.Id, domain.Host.Id);

            HostRoomDisplayDTO hostDto = new HostRoomDisplayDTO
            {
                Id = userId,
                Nickname = hostDomain.Nickname
            };

            return new HallRoomDTO
            {
                Id = domain.Id,
                AllowJoin = domain.AllowJoin,
                Host = hostDto,
                Game = domain.Game,
                Title = domain.Title,
                Description = domain.Description,
                Fullness = domain.Fullness,
                MaxSeats = domain.MaxSeats
            };
        }

        public async Task<Result<GameSignature>> JoinRoom(long userId, int roomId)
        {
            RoomDomain? room = roomRepository.GetRoom(roomId);
            if(room is null)
            {
                return Errors.RoomNotFound(roomId);
            }

            int? currentRoomId = roomRepository.GetRoomIdByUser(userId);
            if(currentRoomId.HasValue)
            {
                if(currentRoomId.Value != roomId)
                {
                    return new Error(ErrorType.FORBIDDEN, ServerErrors.PlayerPresentInOtherRoom);
                }

                return room.Game;
            }

            bool isHost = room.Host.Id == userId; // If we are host
            bool isHostPresent = roomRepository.IsHostPresent(roomId);
            if(!isHost && !isHostPresent)
            {
                // Not allow to join if host is not present yet
                return new Error(ErrorType.FORBIDDEN, ServerErrors.HostNotPresentInRoom);
            }

            if(!room.AllowJoin && !isHost)
            {
                return new Error(ErrorType.FORBIDDEN, ServerErrors.JoinRoomFailed);
            }

            if(isHost && roomRepository.IsHostPresent(roomId))
            {
                // Just return the result
                return room.Game;
            }

            // We are not in the room. Add and return the result
            string nickname;
            if(userId < 0L)
            {
                // It's guest
                GuestEntity? guestEntity = guestRepository.GetGuest(userId);
                if(guestEntity is null)
                {
                    return Errors.Unauthorized();
                }

                nickname = guestEntity.Username;
            }
            else
            {
                UserEntity? userEntity = await userRepository.GetUser(userId);
                if(userEntity is null)
                {
                    return Errors.Unauthorized();
                }

                nickname = userEntity.Nickname;
            }

            UserRoomDomain userDomain = new UserRoomDomain
            {
                Id = userId,
                Nickname = nickname,
                IsReady = false
            };
            roomRepository.AddUserToRoom(roomId, userDomain);
            return room.Game;
        }
    }
}