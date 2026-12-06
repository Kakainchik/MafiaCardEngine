using GameLogic.ClassicMafia.Attributes;
using GameLogic.Interfaces;
using System.Reflection;

namespace GameLogic.ClassicMafia.Extensions
{
    public static class AttributeExtension
    {
        public static Team GetTeam(this ITarget target)
        {
            TeamAttribute? attr = target.GetType().GetCustomAttribute<TeamAttribute>();
            return attr?.ItsTeam
                ?? throw new InvalidOperationException($"The {nameof(TeamAttribute)} is not set for [{target}].");
        }

        public static RoleCategory GetRCategory(this Role role)
        {
            CategoryAttribute? attr = role.GetType().GetCustomAttribute<CategoryAttribute>();
            return attr?.Category
                ?? throw new InvalidOperationException($"The {nameof(CategoryAttribute)} is not set for [{role}].");
        }

        public static ChatScopeAttribute GetChatScopeAttribute(this Role role)
        {
            ChatScopeAttribute? attr = role.GetType().GetCustomAttribute<ChatScopeAttribute>();
            return attr
                ?? throw new InvalidOperationException($"The {nameof(ChatScopeAttribute)} is not set for [{role}].");
        }

        public static ChatScopeAttribute GetChatScopeAttribute(this Type roleType)
        {
            InvalidOperationException ex = new InvalidOperationException($"The {nameof(ChatScopeAttribute)} is not set for [{roleType}].");
            if(roleType.IsSubclassOf(typeof(Role)))
            {
                ChatScopeAttribute? attr = roleType.GetCustomAttribute<ChatScopeAttribute>();
                return attr ?? throw ex;
            }
            else
            {
                throw ex;
            }
        }
    }
}