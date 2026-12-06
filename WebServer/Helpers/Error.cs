using WebServer.Resources;

namespace WebServer.Helpers
{
    public enum ErrorType
    {
        UNAUTHORIZED,
        NOT_FOUND,
        VALIDATION,
        FORBIDDEN,
        NOT_SUPPORTED,
        CONFLICT
    }

    public record class Error(ErrorType Type, string Description);

    public static class Errors
    {
        /// <summary>
        /// Creates an error representing unauthorized access.
        /// </summary>
        public static Error Unauthorized() =>
            new Error(ErrorType.UNAUTHORIZED,
                string.Empty);

        public static Error InvalidRefreshToken() =>
            new Error(ErrorType.VALIDATION,
                ServerErrors.InvalidRefreshToken);

        public static Error RoomNotFound(int roomId) =>
            new Error(ErrorType.NOT_FOUND,
                    string.Format(ServerErrors.RoomNotFound, roomId));

        public static Error RoomNotExist() =>
            new Error(ErrorType.NOT_FOUND,
                    ServerErrors.RoomNotExist);

        public static Error SessionNotFound(int roomId) =>
            new Error(ErrorType.NOT_FOUND,
                    string.Format(ServerErrors.ActiveGameNotFound, roomId));

        public static Error PlayerNotFoundInRoom(long userId, int roomId) =>
            new Error(ErrorType.FORBIDDEN,
                    string.Format(ServerErrors.PlayerNotFoundInRoom, userId, roomId));

        public static Error PlayerNotPresentInRoom(long userId) =>
            new Error(ErrorType.VALIDATION,
                    string.Format(ServerErrors.PlayerNotPresentInRoom, userId));
    }
}