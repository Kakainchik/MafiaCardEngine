using WebServer.Helpers;
using WebServer.Model.User;
using WebServer.Resources;
using WebServer.Shared.Model;

namespace WebServer.Services
{
    public interface IUserService
    {
        Task<Result> CreateUser(string username, string password, string? nickname);
        Task<UserProfileDTO?> GetUser(long userId);
        Task<IEnumerable<UserProfileDTO>> GetUsers(int page);
        Task<bool> IsUserExist(string username);
        Task<bool> IsGuestExist(string username);
        Task<Result> UpdateNickname(long userId, string? nickname);
        Result<GuestDTO> AddGuest(string username);
    }

    public class UserService : IUserService
    {
        private const int PAGE_SIZE = 100;

        private readonly IUserRepository userRepository;
        private readonly IGuestRepository guestRepository;

        public UserService(IUserRepository userRepository,
            IGuestRepository guestRepository)
        {
            this.userRepository = userRepository;
            this.guestRepository = guestRepository;
        }

        public async Task<Result> CreateUser(string username, string password, string? nickname)
        {
            bool usernameExist = await userRepository.IsUserExist(username);
            bool guestRemoved = guestRepository.TryRemoveExpiredGuest(username);
            if(usernameExist || !guestRemoved)
            {
                return new Error(ErrorType.CONFLICT, ServerErrors.UsernameAlreadyUsed);
            }

            string desiredNickname;
            if(string.IsNullOrWhiteSpace(nickname))
            {
                desiredNickname = username;
            }
            else
            {
                if(await userRepository.IsNicknameExist(nickname))
                {
                    return new Error(ErrorType.CONFLICT, ServerErrors.NicknameAlreadyUsed);
                }
                desiredNickname = nickname;
            }

            UserEntity newEntity = new UserEntity()
            {
                Username = username,
                Hash = PasswordHasher.CreateHash(password),
                RefreshTokens = new List<RefreshTokenEntity>(),
                Nickname = desiredNickname
            };
            await userRepository.AddUser(newEntity);

            return Result.Success();
        }

        public async Task<UserProfileDTO?> GetUser(long userId)
        {
            UserEntity? entity = await userRepository.GetUser(userId);

            if(entity == null)
            {
                return null;
            }

            return new UserProfileDTO
            {
                Id = entity.Id,
                Username = entity.Username,
                Nickname = entity.Nickname ?? entity.Username
            };
        }

        public async Task<IEnumerable<UserProfileDTO>> GetUsers(int page)
        {
            page = Math.Abs(page);
            int offset = PAGE_SIZE * (page - 1);
            Range listRange = offset..(offset + PAGE_SIZE);

            IEnumerable<UserEntity> entities = await userRepository.GetUsers(listRange);

            // Map to UserProfileDTO
            return entities.Select<UserEntity, UserProfileDTO>(e =>
            {
                return new UserProfileDTO
                {
                    Id = e.Id,
                    Username = e.Username,
                    Nickname = e.Nickname ?? e.Username
                };
            });
        }

        public async Task<bool> IsGuestExist(string username)
        {
            return await userRepository.IsUserExist(username)
                || await userRepository.IsNicknameExist(username)
                || guestRepository.IsGuestExist(username);
        }

        public async Task<bool> IsUserExist(string username)
        {
            return await userRepository.IsUserExist(username)
                || await userRepository.IsNicknameExist(username);
        }

        public async Task<Result> UpdateNickname(long userId, string? nickname)
        {
            UserEntity? user = await userRepository.GetUser(userId);
            if(user is null)
            {
                return Errors.Unauthorized();
            }

            if(nickname is not null && await userRepository.IsNicknameExist(nickname))
            {
                return new Error(ErrorType.CONFLICT, ServerErrors.NicknameAlreadyUsed);
            }

            user.Nickname = nickname ?? user.Username;
            await userRepository.UpdateUser(user);

            return Result.Success();
        }

        public Result<GuestDTO> AddGuest(string username)
        {
            GuestEntity? entity = guestRepository.AddGuest(username);
            if(entity is null)
            {
                return new Error(ErrorType.CONFLICT, ServerErrors.UsernameAlreadyUsed);
            }

            GuestDTO dto = new GuestDTO
            {
                Id = entity.Id,
                Username = username
            };
            return dto;
        }
    }
}