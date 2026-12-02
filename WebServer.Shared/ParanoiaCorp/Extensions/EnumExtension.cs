using GameLogic.ParanoiaCorp.Attributes;
using System.Reflection;
using ExecutorAttribute = GameLogic.Attributes.ExecutorAttribute;
using WebServer.Shared.ParanoiaCorp.Model;
using WebServer.Shared.ParanoiaCorp.Resources;
using WebServer.Shared.Attributes;
using GameLogic.Cycles;
using GameLogic.ParanoiaCorp.Cycles;

namespace WebServer.Shared.ParanoiaCorp.Extensions
{
    public static class EnumExtension
    {
        public static IReadOnlyDictionary<string, long> GetSignature<TEnum>(this TEnum _)
            where TEnum : struct, Enum
        {
            return GetSignature(typeof(TEnum));
        }

        public static IReadOnlyDictionary<string, long> GetSignature(this Type enumType)
        {
            if(!enumType.IsEnum)
            {
                throw new ArgumentException($"Type {enumType.Name} is not Enum.", nameof(enumType));
            }

            Array values = Enum.GetValues(enumType);
            IDictionary<string, long> result = new Dictionary<string, long>(values.Length, StringComparer.Ordinal);

            for(int i = 0; i < values.Length; i++)
            {
                object value = values.GetValue(i)!;
                result.Add(value.ToString()!, Convert.ToInt64(value));
            }

            return result.AsReadOnly();
        }

        public static GameStage MapStage(this ICycle cycle)
        {
            return cycle switch
            {
                IntroductoryDayCycle => GameStage.INTRODUCTORY,
                MorningCycle => GameStage.MORNING,
                DirectorBoardCycle => GameStage.DIRECTOR_BOARD,
                EveningCycle => GameStage.EVENING,
                OvertimeCycle => GameStage.OVERTIME,
                EndGameCycle => GameStage.ENDGAME,
                _ => throw new ArgumentException("Uknown cycle provided", nameof(cycle))
            };
        }

        public static string GetLocalizedName(this RoleSignature role)
        {
            string standart = string.Empty;
            FieldInfo? fi = role.GetType().GetField(role.ToString());
            if(fi is not null)
            {
                LocalizedDescriptionAttribute attr =
                    fi.GetCustomAttributes<LocalizedDescriptionAttribute>()
                    .Single(a => a.Locilize == RoleLocilize.NAME);

                return attr?.Description ?? standart;
            }
            return standart;
        }

        public static string GetLocilizedDescription(this RoleSignature role)
        {
            string standart = string.Empty;
            FieldInfo? fi = role.GetType().GetField(role.ToString());
            if(fi is not null)
            {
                LocalizedDescriptionAttribute attr =
                    fi.GetCustomAttributes<LocalizedDescriptionAttribute>()
                    .Single(a => a.Locilize == RoleLocilize.DESCRIPTION);

                return attr?.Description ?? standart;
            }
            return standart;
        }

        public static string GetLocilizedAbility(this RoleSignature role)
        {
            string standart = string.Empty;
            FieldInfo? fi = role.GetType().GetField(role.ToString());
            if(fi is not null)
            {
                LocalizedDescriptionAttribute attr =
                    fi.GetCustomAttributes<LocalizedDescriptionAttribute>()
                    .Single(a => a.Locilize == RoleLocilize.ABILITY);

                return attr?.Description ?? standart;
            }
            return standart;
        }

        public static string GetLocilizedBelonging(this RoleSignature role)
        {
            switch(role.GetTeam())
            {
                case Team.CORPORATION:
                    return TeamNames.Corporation;
                case Team.SYNDICATE:
                    return TeamNames.Syndicate;
                case Team.STARTUP:
                    return TeamNames.Startup;
                case Team.OUTSOURCE:
                    return TeamNames.Outsource;
                case Team.SINGLES:
                    return TeamNames.Singles;
                default:
                    throw new ArgumentException("Invalid team", nameof(role));
            }
        }

        public static string GetLocilizedBelonging(this Team team)
        {
            switch(team)
            {
                case Team.CORPORATION:
                    return TeamNames.Corporation;
                case Team.SYNDICATE:
                    return TeamNames.Syndicate;
                case Team.STARTUP:
                    return TeamNames.Startup;
                case Team.OUTSOURCE:
                    return TeamNames.Outsource;
                case Team.SINGLES:
                    return TeamNames.Singles;
                default:
                    throw new ArgumentException("Invalid team", nameof(team));
            }
        }
    }
}