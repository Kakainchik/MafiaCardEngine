using GameLogic.Interfaces;
using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Roles;
using System.Reflection;
using WebServer.Shared.Attributes;
using Role = GameLogic.Roles.Role;
using Team = GameLogic.ParanoiaCorp.Attributes.Team;
using TeamAttribute = GameLogic.ParanoiaCorp.Attributes.TeamAttribute;
using ChatScopeAttribute = GameLogic.ParanoiaCorp.Attributes.ChatScopeAttribute;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Shared.ParanoiaCorp.Extensions
{
    public static class RoleExtension
    {
        private const string ROLE_VALID_ERROR = "Such role is not valid.";

        public static Type GetRoleType(this RoleSignature signature)
        {
            FieldInfo? fi = signature.GetType().GetField(signature.ToString());
            RoleTypeAttribute? attr = fi?.GetCustomAttribute<RoleTypeAttribute>();

            return attr?.RoleType ??
                throw new CustomAttributeFormatException("The signature is not associated to any role.");
        }

        public static bool IsUnique(this RoleSignature signature)
        {
            Type roleType = signature.GetRoleType();
            UniqueAttribute? attr = roleType.GetCustomAttribute<UniqueAttribute>();
            return attr != null;
        }

        /// <summary>
        /// Convert App role enumerator into Logic Game Role instance.
        /// </summary>
        /// <returns>Logic role instance.</returns>
        public static Role MakeGameRole(this RoleSignature signature)
        {
            Type roleType = signature.GetRoleType();
            ConstructorInfo? ci = roleType.GetConstructor(Type.EmptyTypes);

            return (Role?)ci?.Invoke(null) ??
                throw new ArgumentException(ROLE_VALID_ERROR, nameof(signature));
        }

        public static RoleSignature IntoSignature(this Type roleType)
        {
            if(roleType == typeof(GeneralDirector)) return RoleSignature.GENERAL_DIRECTOR;
            if(roleType == typeof(Clerk)) return RoleSignature.CLERK;
            if(roleType == typeof(SecuritySpecialist)) return RoleSignature.SECURITY_SPECIALIST;
            if(roleType == typeof(Auditor)) return RoleSignature.AUDITOR;
            if(roleType == typeof(HRManager)) return RoleSignature.HR_MANAGER;
            if(roleType == typeof(SystemAdministrator)) return RoleSignature.SYSTEM_ADMINISTRATOR;
            if(roleType == typeof(AnticrisisManager)) return RoleSignature.ANTICRISIS_MANAGER;
            if(roleType == typeof(Intern)) return RoleSignature.INTERN;
            if(roleType == typeof(ScrumMaster)) return RoleSignature.SCRUM_MASTER;
            if(roleType == typeof(Shareholder)) return RoleSignature.SHAREHOLDER;
            if(roleType == typeof(LayoffCandidate)) return RoleSignature.LAYOFF_CANDIDATE;
            if(roleType == typeof(MasterOfCompromising)) return RoleSignature.MASTER_OF_COMPROMISING;
            if(roleType == typeof(Spy)) return RoleSignature.SPY;
            if(roleType == typeof(Hacker)) return RoleSignature.HACKER;
            if(roleType == typeof(ShadowDirector)) return RoleSignature.SHADOW_DIRECTOR;
            if(roleType == typeof(StartupFounder)) return RoleSignature.STARUP_FOUNDER;
            if(roleType == typeof(Evangelist)) return RoleSignature.EVANGELIST;
            if(roleType == typeof(Raider)) return RoleSignature.RAIDER;
            if(roleType == typeof(PoliticalStrategist)) return RoleSignature.POLITICAL_STRATEGIST;
            if(roleType == typeof(Outsourcer)) return RoleSignature.OUTSOURCER;
            if(roleType == typeof(AlumniManager)) return RoleSignature.ALUMNI_MANAGER;
            throw new ArgumentException(ROLE_VALID_ERROR, nameof(roleType));
        }

        /// <summary>
        /// Represent Role class as App enumerator of roles.
        /// </summary>
        /// <returns>Role signature value.</returns>
        public static RoleSignature IntoSignature(this ITarget role)
        {
            return role switch
            {
                GeneralDirector => RoleSignature.GENERAL_DIRECTOR,
                Clerk => RoleSignature.CLERK,
                SecuritySpecialist => RoleSignature.SECURITY_SPECIALIST,
                Auditor => RoleSignature.AUDITOR,
                HRManager => RoleSignature.HR_MANAGER,
                SystemAdministrator => RoleSignature.SYSTEM_ADMINISTRATOR,
                AnticrisisManager => RoleSignature.ANTICRISIS_MANAGER,
                Intern => RoleSignature.INTERN,
                ScrumMaster => RoleSignature.SCRUM_MASTER,
                Shareholder => RoleSignature.SHAREHOLDER,
                LayoffCandidate => RoleSignature.LAYOFF_CANDIDATE,
                MasterOfCompromising => RoleSignature.MASTER_OF_COMPROMISING,
                Spy => RoleSignature.SPY,
                Hacker => RoleSignature.HACKER,
                ShadowDirector => RoleSignature.SHADOW_DIRECTOR,
                StartupFounder => RoleSignature.STARUP_FOUNDER,
                Evangelist => RoleSignature.EVANGELIST,
                Raider => RoleSignature.RAIDER,
                PoliticalStrategist => RoleSignature.POLITICAL_STRATEGIST,
                Outsourcer => RoleSignature.OUTSOURCER,
                AlumniManager => RoleSignature.ALUMNI_MANAGER,
                _ => throw new ArgumentException(ROLE_VALID_ERROR, nameof(role))
            };
        }


        public static Team GetTeam(this RoleSignature signature)
        {
            Type roleType = signature.GetRoleType();
            TeamAttribute? teamAttr = roleType.GetCustomAttribute<TeamAttribute>();

            return teamAttr?.ItsTeam ?? default;
        }

        public static ChatScopeAttribute[] GetChatScopes(this RoleSignature signature)
        {
            Type roleType = signature.GetRoleType();
            ChatScopeAttribute[] attrs = (ChatScopeAttribute[])roleType.GetCustomAttributes(typeof(ChatScopeAttribute), false);

            return attrs;
        }

        public static ExecutorAttribute GetExecutorAttribute(this RoleSignature signature)
        {
            Type roleType = signature.GetRoleType();
            ExecutorAttribute? attr = roleType.GetCustomAttribute<ExecutorAttribute>();

            if(attr is null)
            {
                throw new CustomAttributeFormatException("This role does not contain an Executor attribute");
            }

            return attr;
        }
    }
}