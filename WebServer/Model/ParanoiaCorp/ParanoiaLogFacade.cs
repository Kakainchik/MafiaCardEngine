using GameLogic;
using GameLogic.Cycles.Night;
using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Roles;
using WebServer.Shared.ParanoiaCorp.Extensions;
using WebServer.Shared.ParanoiaCorp.GameObjects;
using WebServer.Resources;
using System.Globalization;
using ActionType = GameLogic.Model.ActionType;

namespace WebServer.Model.ParanoiaCorp
{
    internal sealed class ParanoiaLogProcessingResult
    {
        public List<LocalizedNewsContent> PublicNews { get; set; } = new();
        public Dictionary<ulong, List<LocalizedReportContent>> PrivateReports { get; set; } = new();
        public Dictionary<ulong, List<LocalizedReportContent>> PostponedReports { get; set; } = new();
    }

    public static class ParanoiaLogFacade
    {
        internal static ParanoiaLogProcessingResult ProcessMorningLogs(
            IReadOnlyCollection<ActionLog> logs,
            GameEngine engine,
            int currentDay)
        {
            var result = new ParanoiaLogProcessingResult();
            string timestamp = DateTime.UtcNow.ToString("HH:mm:ss");

            void AddPublicNews(string key, string category = "NOTICE", params object?[] arguments)
            {
                result.PublicNews.Add(new LocalizedNewsContent
                {
                    Messages = ParanoiaMessages.GetForSupportedCultures(key, arguments),
                    Timestamp = timestamp,
                    Category = category
                });
            }

            void AddPrivateRoleReport(ulong userId, string key, string targetName, string roleKey, bool isPostponed = false, params object?[] prefixArguments)
            {
                var targetDict = isPostponed ? result.PostponedReports : result.PrivateReports;
                if(!targetDict.ContainsKey(userId))
                {
                    targetDict[userId] = new List<LocalizedReportContent>();
                }

                targetDict[userId].Add(new LocalizedReportContent
                {
                    Messages = ParanoiaMessages.SupportedCultures.ToDictionary(
                        cultureName => cultureName,
                        cultureName =>
                        {
                            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);
                            object?[] arguments = prefixArguments
                                .Append(targetName)
                                .Append(ParanoiaMessages.GetRoleContent(roleKey, "Name", culture))
                                .ToArray();
                            return ParanoiaMessages.Get(key, culture, arguments);
                        },
                        StringComparer.OrdinalIgnoreCase),
                    Timestamp = timestamp,
                    IsPostponed = isPostponed
                });
            }

            void AddPrivateReport(ulong userId, string key, bool isPostponed = false, params object?[] arguments)
            {
                var targetDict = isPostponed ? result.PostponedReports : result.PrivateReports;
                if(!targetDict.ContainsKey(userId))
                {
                    targetDict[userId] = new List<LocalizedReportContent>();
                }
                targetDict[userId].Add(new LocalizedReportContent
                {
                    Messages = ParanoiaMessages.GetForSupportedCultures(key, arguments),
                    Timestamp = timestamp,
                    IsPostponed = isPostponed
                });
            }

            // 1. Process Control Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.CONTROL))
            {
                if(action.Executor.Owner != null)
                {
                    AddPrivateReport(action.Executor.Owner.Id, "LogControlExecutor");
                }
                if(action.Target.Owner != null)
                {
                    AddPrivateReport(action.Target.Owner.Id, "LogControlTarget");
                }
            }

            // 2. Process Swap Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.SWAP))
            {
                if(action.Target.Owner != null)
                {
                    AddPrivateReport(action.Target.Owner.Id, "LogSwapTarget");
                }
            }

            // 3. Process Recruitment Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.RECRUIT))
            {
                if(action.Executor is ShadowDirectorRole)
                {
                    if(action.Executor.Owner != null)
                    {
                        if(action.Success)
                        {
                            AddPrivateReport(action.Executor.Owner.Id, "LogRecruitSyndicateSuccessExecutor");
                        }
                        else
                        {
                            AddPrivateReport(action.Executor.Owner.Id, "LogRecruitSyndicateFailureExecutor");
                        }
                    }

                    if(action.Target.Owner != null)
                    {
                        if(action.Success)
                        {
                            AddPrivateReport(action.Target.Owner.Id, "LogRecruitSyndicateSuccessTarget");

                            // Convert to Master of Compromising
                            Player? player = engine.Players.FirstOrDefault(p => p.Id == action.Target.Owner.Id);
                            if(player != null && player.IsAlive)
                            {
                                player.ChangeRole(new MasterOfCompromisingRole());
                            }
                        }
                        else
                        {
                            AddPrivateReport(action.Target.Owner.Id, "LogRecruitSyndicateFailureTarget");
                        }
                    }
                }
                else if(action.Executor is StartupFounderRole)
                {
                    if(action.Executor.Owner != null)
                    {
                        if(action.Success)
                        {
                            AddPrivateReport(action.Executor.Owner.Id, "LogRecruitStartupSuccessExecutor");
                        }
                        else
                        {
                            AddPrivateReport(action.Executor.Owner.Id, "LogRecruitStartupFailureExecutor");
                        }
                    }

                    if(action.Target.Owner != null)
                    {
                        if(action.Success)
                        {
                            AddPrivateReport(action.Target.Owner.Id, "LogRecruitStartupSuccessTarget");

                            Player? player = engine.Players.FirstOrDefault(p => p.Id == action.Target.Owner.Id);
                            if(player != null && player.IsAlive)
                            {
                                player.ChangeRole(new EvangelistRole());
                            }
                        }
                        else
                        {
                            AddPrivateReport(action.Target.Owner.Id, "LogRecruitStartupFailureTarget");
                        }
                    }
                }
            }

            // 4. Process Block Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.BLOCK))
            {
                if(action.Target.Owner != null)
                {
                    if(action.Target == action.Executor)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogBlockSelf");
                    }
                    else if(action.Target is SystemAdministratorRole || action.Target is HackerRole)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogBlockIntrusion");
                    }
                    else
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogBlockTarget");
                    }
                }
            }

            // 5. Process Investigation Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.INVESTIGATE))
            {
                static RoleInfoContent? ResolveRole(ActionLog invAction)
                {
                    if(invAction.Target is ShadowDirectorRole || invAction.Target is StartupFounderRole)
                    {
                        // Masked as a random loyal Corporation role
                        var corpRoles = new[] { RoleSignature.CLERK, RoleSignature.HR_MANAGER, RoleSignature.INTERN, RoleSignature.SCRUM_MASTER };
                        var picked = corpRoles[Random.Shared.Next(corpRoles.Length)];
                        var info = ParanoiaRoleCatalogue.GetRoleInfo(picked);
                        return info;
                    }
                    else
                    {
                        var sig = invAction.Target.IntoSignature();
                        var info = ParanoiaRoleCatalogue.GetRoleInfo(sig);
                        return info;
                    }
                }

                if(action.Executor is SpyRole)
                {
                    if(action.Executor.Owner != null)
                    {
                        RoleInfoContent? role = ResolveRole(action);
                        string targetName = action.Target.Owner?.ToString() ?? ParanoiaMessages.GetCurrent("TargetEmployee");
                        AddPrivateRoleReport(action.Executor.Owner.Id, "LogSpyReport", targetName, role?.RoleKey ?? "CLERK");
                    }
                }
                else if(action.Executor is SecuritySpecialistRole)
                {
                    if(action.Executor.Owner != null)
                    {
                        bool isPeaceful = action.Target.GetTeam() == Team.CORPORATION;
                        if(action.Target is ShadowDirectorRole || action.Target is StartupFounderRole)
                        {
                            isPeaceful = true; // Masked as peaceful
                        }

                        if(isPeaceful)
                        {
                            AddPrivateReport(action.Executor.Owner.Id, "LogInvestigationLoyal");
                        }
                        else
                        {
                            AddPrivateReport(action.Executor.Owner.Id, "LogInvestigationDangerous");
                        }
                    }
                }
                else if(action.Executor is AuditorRole)
                {
                    if(action.Executor.Owner != null)
                    {
                        RoleInfoContent? role = ResolveRole(action);
                        string targetName = action.Target.Owner?.ToString() ?? ParanoiaMessages.GetCurrent("TargetEmployee");
                        AddPrivateRoleReport(action.Executor.Owner.Id, "LogAuditReport", targetName, role?.RoleKey ?? "CLERK", true, currentDay);
                    }
                }
            }

            // 6. Process Fire / Kill Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.KILL))
            {
                if(!action.Success)
                {
                    if(action.Executor.Owner != null)
                    {
                        AddPrivateReport(action.Executor.Owner.Id, "LogDismissalRejected");
                    }
                }
                else if(action.Executor == action.Target)
                {
                    bool swapped = logs.Any(l => l.Action == ActionType.SWAP && l.Target == action.Executor);
                    if(swapped)
                    {
                        AddPublicNews("LogSelfDismissalIncident", "INCIDENT");
                    }
                    else
                    {
                        if(action.Target.Owner != null)
                        {
                            AddPrivateReport(action.Target.Owner.Id, "LogResignationPrivate");
                        }
                        AddPublicNews("LogResignationPublic", "RESIGNATION");
                    }
                }
                else if(action.Executor is MasterOfCompromisingRole)
                {
                    if(action.Target.Owner != null)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogCompromisedEmail");
                    }
                    AddPublicNews("LogSyndicateDismissalThreat", "DISMISSAL_THREAT");
                }
                else if(action.Executor is AnticrisisManagerRole)
                {
                    if(action.Target.Owner != null)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogAnticrisisTarget");
                    }
                    AddPublicNews("LogAnticrisisPublic", "DISMISSAL_THREAT");
                }
                else if(action.Executor is RaiderRole)
                {
                    if(action.Target.Owner != null)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogRaiderTarget");
                    }
                    AddPublicNews("LogRaiderPublic", "DISMISSAL_THREAT");
                }
            }

            // 7. Process Protection Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.PROTECT))
            {
                if(action.Success)
                {
                    if(action.Executor.Owner != null)
                    {
                        AddPrivateReport(action.Executor.Owner.Id, "LogProtectionExecutor");
                    }
                    if(action.Target.Owner != null)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogProtectionTarget");
                    }
                }
            }

            // 8. Process Resurrection Actions
            foreach(var action in logs.Where(a => a.Action == ActionType.RESSURECT))
            {
                if(action.Success)
                {
                    if(action.Target.Owner != null)
                    {
                        AddPrivateReport(action.Target.Owner.Id, "LogResurrectionTarget");

                        Player? player = engine.Players.FirstOrDefault(p => p.Id == action.Target.Owner.Id);
                        if(player != null)
                        {
                            player.IsAlive = true;
                            player.ChangeRole(new OutsourcerRole());
                            player.Role.IsAlive = true;
                        }
                    }
                    AddPublicNews("LogResurrectionPublic", "RETURN");
                }
            }

            if(result.PublicNews.Count == 0)
            {
                AddPublicNews("LogRoutine", "ROUTINE");
            }

            return result;
        }
    }
}
