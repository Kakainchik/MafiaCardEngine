using System.Globalization;
using System.Resources;

namespace WebServer.Resources
{
    public static class ParanoiaMessages
    {
        public const string DefaultCultureName = "en-US";
        private static readonly HashSet<string> SupportedCultureNames = new(StringComparer.OrdinalIgnoreCase)
        {
            DefaultCultureName,
            "ru-RU"
        };

        private static readonly ResourceManager Manager =
            new("WebServer.Resources.ParanoiaMessages", typeof(ParanoiaMessages).Assembly);

        public static IReadOnlyCollection<string> SupportedCultures => SupportedCultureNames;

        public static CultureInfo GetSupportedCulture(string? cultureName)
        {
            if(cultureName is not null
                && SupportedCultureNames.Contains(cultureName)
                && CultureInfo.GetCultureInfo(cultureName) is CultureInfo culture)
            {
                return culture;
            }

            return CultureInfo.GetCultureInfo(DefaultCultureName);
        }

        public static string Get(string key, CultureInfo culture, params object?[] arguments)
        {
            culture = GetSupportedCulture(culture.Name);
            string message = Manager.GetString(key, culture) ?? key;
            return arguments.Length == 0 ? message : string.Format(culture, message, arguments);
        }

        public static Dictionary<string, string> GetForSupportedCultures(string key, params object?[] arguments)
        {
            return SupportedCultureNames.ToDictionary(
                cultureName => cultureName,
                cultureName => Get(key, CultureInfo.GetCultureInfo(cultureName), arguments),
                StringComparer.OrdinalIgnoreCase);
        }

        public static string GetCurrent(string key, params object?[] arguments)
        {
            return Get(key, CultureInfo.CurrentUICulture, arguments);
        }

        public static string GetRoleContent(string roleKey, string content, CultureInfo culture)
        {
            return Get($"Role_{roleKey}_{content}", culture);
        }

        public static string GetTeamName(byte team, CultureInfo culture)
        {
            return Get($"Team_{team}", culture);
        }
    }
}
