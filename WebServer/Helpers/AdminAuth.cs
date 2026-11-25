using System.Security.Cryptography;
using System.Text;

namespace WebServer.Helpers
{
    /// <summary>
    /// Hardcoded administrator("host") credentials.
    /// Defaults below can be overridden with ADMIN_LOGIN / ADMIN_PASSWORD environment variables.
    /// </summary>
    public static class AdminAuth
    {
        private const string DefaultLogin = "admin";
        private const string DefaultPassword = "Zj3hUMhS2Pg4mlQ4DZFf";

        public static string Login =>
            Environment.GetEnvironmentVariable("ADMIN_LOGIN") is { Length: > 0 } l ? l : DefaultLogin;

        private static string Password =>
            Environment.GetEnvironmentVariable("ADMIN_PASSWORD") is { Length: > 0 } p ? p : DefaultPassword;

        /// <summary>True if the nickname is the reserved administrator name(case-insensitive).</summary>
        public static bool IsAdminName(string? name) =>
            string.Equals(name?.Trim(), Login, StringComparison.OrdinalIgnoreCase);

        public static bool Verify(string? login, string? password)
        {
            bool loginOk = CryptographicOperations.FixedTimeEquals(Hash(login ?? string.Empty), Hash(Login));
            bool passOk = CryptographicOperations.FixedTimeEquals(Hash(password ?? string.Empty), Hash(Password));
            return loginOk & passOk;
        }

        private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
    }
}
