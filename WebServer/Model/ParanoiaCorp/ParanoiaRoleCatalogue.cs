using WebServer.Shared.ParanoiaCorp.GameObjects;

namespace WebServer.Model.ParanoiaCorp
{
    public static class ParanoiaRoleCatalogue
    {
        private static readonly Dictionary<RoleSignature, RoleInfoContent> RolesMap = new();

        static ParanoiaRoleCatalogue()
        {
            Register(RoleSignature.GENERAL_DIRECTOR, "GENERAL_DIRECTOR", 0, "🏢", "#0d9488", true, "NONE");
            Register(RoleSignature.CLERK, "CLERK", 0, "🏢", "#0d9488", false, "NONE");
            Register(RoleSignature.SECURITY_SPECIALIST, "SECURITY_SPECIALIST", 0, "🏢", "#0d9488", false, "TARGET");
            Register(RoleSignature.AUDITOR, "AUDITOR", 0, "🏢", "#0d9488", false, "TARGET");
            Register(RoleSignature.HR_MANAGER, "HR_MANAGER", 0, "🏢", "#0d9488", false, "TARGET");
            Register(RoleSignature.SYSTEM_ADMINISTRATOR, "SYSTEM_ADMINISTRATOR", 0, "🏢", "#0d9488", false, "TARGET");
            Register(RoleSignature.ANTICRISIS_MANAGER, "ANTICRISIS_MANAGER", 0, "🏢", "#0d9488", false, "TARGET");
            Register(RoleSignature.INTERN, "INTERN", 0, "🏢", "#0d9488", false, "NONE");
            Register(RoleSignature.SCRUM_MASTER, "SCRUM_MASTER", 0, "🏢", "#0d9488", false, "TARGET_TARGET");
            Register(RoleSignature.SHAREHOLDER, "SHAREHOLDER", 0, "🏢", "#0d9488", false, "NONE");
            Register(RoleSignature.LAYOFF_CANDIDATE, "LAYOFF_CANDIDATE", 0, "🏢", "#0d9488", false, "NONE");
            Register(RoleSignature.MASTER_OF_COMPROMISING, "MASTER_OF_COMPROMISING", 1, "🕵️", "#b91c1c", false, "TARGET_ANYTARGET");
            Register(RoleSignature.SPY, "SPY", 1, "🕵️", "#b91c1c", false, "TARGET");
            Register(RoleSignature.HACKER, "HACKER", 1, "🕵️", "#b91c1c", false, "TARGET");
            Register(RoleSignature.SHADOW_DIRECTOR, "SHADOW_DIRECTOR", 1, "🕵️", "#b91c1c", true, "TARGET");
            Register(RoleSignature.STARUP_FOUNDER, "STARUP_FOUNDER", 2, "🚀", "#4d7c0f", true, "TARGET");
            Register(RoleSignature.EVANGELIST, "EVANGELIST", 2, "🚀", "#4d7c0f", false, "NONE");
            Register(RoleSignature.RAIDER, "RAIDER", 4, "⚖️", "#701a75", false, "TARGET");
            Register(RoleSignature.POLITICAL_STRATEGIST, "POLITICAL_STRATEGIST", 4, "⚖️", "#701a75", false, "TARGET_ANYTARGET");
            Register(RoleSignature.OUTSOURCER, "OUTSOURCER", 3, "💼", "#b45309", false, "TARGET");
            Register(RoleSignature.ALUMNI_MANAGER, "ALUMNI_MANAGER", 3, "💼", "#b45309", true, "NONE");
        }

        private static void Register(RoleSignature signature, string roleKey, byte team, string indicator, string color, bool isUnique, string executorType)
        {
            RolesMap[signature] = new RoleInfoContent
            {
                Signature = (byte)signature,
                RoleKey = roleKey,
                Team = team,
                FactionIndicator = indicator,
                FactionColor = color,
                IsUnique = isUnique,
                ExecutorType = executorType
            };
        }

        public static IReadOnlyCollection<RoleInfoContent> GetAllRoles() => RolesMap.Values.ToList().AsReadOnly();

        public static RoleInfoContent? GetRoleInfo(RoleSignature signature)
        {
            RolesMap.TryGetValue(signature, out var role);
            return role;
        }

        public static RoleInfoContent? GetRoleInfo(string roleKey)
        {
            return RolesMap.Values.FirstOrDefault(r => r.RoleKey.Equals(roleKey, StringComparison.OrdinalIgnoreCase));
        }
    }
}