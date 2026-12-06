using GameLogic.Attributes;
using GameLogic.Interfaces;
using System.Reflection;

namespace GameLogic.Extensions
{
    public static class AttributeExtension
    {
        public static int GetNumberAbilities(this Role role)
        {
            ExecutorAttribute? attr = role.GetType().GetCustomAttribute<ExecutorAttribute>();
            return attr?.NumberAbilities
                ?? throw new InvalidOperationException($"The {nameof(ExecutorAttribute)} is not set for [{role}].");
        }

        public static int GetNumberAbilities(this IExecutor executor)
        {
            ExecutorAttribute? attr = executor.GetType().GetCustomAttribute<ExecutorAttribute>();
            return attr?.NumberAbilities
                ?? throw new InvalidOperationException($"The {nameof(ExecutorAttribute)} is not set for [{executor}].");
        }

        public static ExecutorType GetExecutorType(this Role role)
        {
            ExecutorAttribute? attr = role.GetType().GetCustomAttribute<ExecutorAttribute>();
            return attr?.EType
                ?? throw new InvalidOperationException($"The {nameof(ExecutorAttribute)} is not set for [{role}].");
        }

        public static ExecutorType GetExecutorType(this IExecutor executor)
        {
            ExecutorAttribute? attr = executor.GetType().GetCustomAttribute<ExecutorAttribute>();
            return attr?.EType
                ?? throw new InvalidOperationException($"The {nameof(ExecutorAttribute)} is not set for [{executor}].");
        }

        public static bool IsUniqie(this Role role)
        {
            UniqueAttribute? attr = role.GetType().GetCustomAttribute<UniqueAttribute>();
            return attr is not null;
        }

        public static APriority GetAbilityPriority(this IAbility ability)
        {
            AbilityPriorityAttribute? attr = ability.GetType().GetCustomAttribute<AbilityPriorityAttribute>();
            return attr?.Priority
                ?? throw new InvalidOperationException($"The {nameof(AbilityPriorityAttribute)} is not set for [{ability}].");
        }
    }
}