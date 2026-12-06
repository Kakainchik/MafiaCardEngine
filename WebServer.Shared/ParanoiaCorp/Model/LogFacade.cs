using GameLogic;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Model;
using GameLogic.ParanoiaCorp.Roles;
using System.ComponentModel;
using WebServer.Shared.ParanoiaCorp.Extensions;

namespace WebServer.Shared.ParanoiaCorp.Model
{
    public static class LogFacade
    {
        public static PostmanPresenter ZipLogs(IReadOnlyCollection<ActionLog> logs)
        {
            IList<InfoType> publicNews = new List<InfoType>();
            IList<Memo> privateMemos = new List<Memo>();
            IList<Memo> postponedMemos = new List<Memo>();

            // 1. Process Control Actions
            IEnumerable<ActionLog> controlActions = logs.Where(action => action.Action == ActionType.CONTROL);
            foreach(ActionLog action in controlActions)
            {
                Memo executorControl = new Memo(action.Executor.Owner!.Id, InfoType.EXECUTOR_CONTROL);
                privateMemos.Add(executorControl);

                Memo targetControl = new Memo(action.Target.Owner!.Id, InfoType.TARGET_CONTROL);
                privateMemos.Add(targetControl);
            }

            // 2. Process Swap Actions
            IEnumerable<ActionLog> swapActions = logs.Where(action => action.Action == ActionType.SWAP);
            foreach(ActionLog action in swapActions)
            {
                Memo targetSwap = new Memo(action.Target.Owner!.Id, InfoType.TARGET_SWAP);
                privateMemos.Add(targetSwap);
            }

            // 3. Process Recruitment Actions
            IEnumerable<ActionLog> recruitActions = logs.Where(log => log.Action == ActionType.RECRUIT);
            foreach(ActionLog action in recruitActions)
            {
                if(action.Executor is ShadowDirector)
                {
                    InfoType exInfo = action.Success
                        ? InfoType.EXECUTOR_SHADOW_DIRECTOR_RECRUIT_SUCCESS
                        : InfoType.EXECUTOR_SHADOW_DIRECTOR_RECRUIT_FAIL;
                    Memo executorShadowDirector = new Memo(action.Executor.Owner!.Id, exInfo);
                    privateMemos.Add(executorShadowDirector);

                    InfoType tarInfo = action.Success
                        ? InfoType.TARGET_SHADOW_DIRECTOR_RECRUIT_SUCCESS
                        : InfoType.TARGET_SHADOW_DIRECTOR_RECRUIT_FAIL;
                    Memo targetShadowDirector = new Memo(action.Target.Owner!.Id, tarInfo);
                    privateMemos.Add(targetShadowDirector);
                }

                if(action.Executor is StartupFounder)
                {
                    if(!action.Success && action.Target is Evangelist)
                        continue;

                    InfoType exInfo = action.Success
                        ? InfoType.EXECUTOR_STARTUP_FOUNDER_RECRUIT_SUCCESS
                        : InfoType.EXECUTOR_STARTUP_FOUNDER_RECRUIT_FAIL;
                    Memo executorStartupFounder = new Memo(action.Executor.Owner!.Id, exInfo);
                    privateMemos.Add(executorStartupFounder);

                    InfoType tarInfo = action.Success
                        ? InfoType.TARGET_STARTUP_FOUNDER_RECRUIT_SUCCESS
                        : InfoType.TARGET_STARTUP_FOUNDER_RECRUIT_FAIL;
                    Memo targetStartupFounder = new Memo(action.Target.Owner!.Id, tarInfo);
                    privateMemos.Add(targetStartupFounder);
                }
            }

            // 4. Process Block Actions
            IEnumerable<ActionLog> blockActions = logs.Where(action => action.Action == ActionType.BLOCK);
            foreach(ActionLog action in blockActions)
            {
                if(action.Target == action.Executor)
                {
                    Memo targetBlockSelf = new Memo(action.Target.Owner!.Id, InfoType.TARGET_BLOCK_SELF);
                    privateMemos.Add(targetBlockSelf);
                }
                else if(action.Target is SystemAdministrator or Hacker)
                {
                    Memo targetBlockOtherBlocker = new Memo(action.Target.Owner!.Id, InfoType.TARGET_BLOCK_OTHER_BLOCKER);
                    privateMemos.Add(targetBlockOtherBlocker);
                }
                else
                {
                    Memo targetBlock = new Memo(action.Target.Owner!.Id, InfoType.TARGET_BLOCK);
                    privateMemos.Add(targetBlock);
                }
            }

            // 5. Process Investigation Actions
            IEnumerable<ActionLog> investigateActions = logs.Where(log => log.Action == ActionType.INVESTIGATE);
            foreach(ActionLog action in investigateActions)
            {
                static RoleSignature CheckAndGetRandomPeacefulRole(ActionLog investigateAction)
                {
                    if(investigateAction.Target is ShadowDirector || investigateAction.Target is StartupFounder)
                    {
                        RoleSignature[] corporationRoles = Enum.GetValues<RoleSignature>()
                            .Where(visual => visual.GetTeam() == Team.CORPORATION)
                            .ToArray();
                        Random.Shared.Shuffle(corporationRoles);
                        return corporationRoles[0];
                    }
                    else
                    {
                        return investigateAction.Target.IntoSignature();
                    }
                }

                if(action.Executor is Spy)
                {
                    RoleSignature investigatedRole = CheckAndGetRandomPeacefulRole(action);
                    Memo executorSpy =
                        new Memo(action.Executor.Owner!.Id, InfoType.EXECUTOR_INVESTIGATE_ROLE, Target: investigatedRole);
                    privateMemos.Add(executorSpy);
                }
                else if(action.Executor is SecuritySpecialist)
                {
                    InfoType infoType = action.Target.GetTeam() == Team.CORPORATION
                        ? InfoType.EXECUTOR_DETECT_PEACEFUL
                        : InfoType.EXECUTOR_DETECT_DANGEROUS;
                    if(action.Target is ShadowDirector || action.Target is StartupFounder)
                    {
                        infoType = InfoType.EXECUTOR_DETECT_PEACEFUL;
                    }

                    Memo executorSecutirySpecialist = new Memo(action.Executor.Owner!.Id, infoType);
                    privateMemos.Add(executorSecutirySpecialist);
                }
                else if(action.Executor is Auditor)
                {
                    // The role in the message is provided as the RoleSignature value
                    RoleSignature investigatedRole = CheckAndGetRandomPeacefulRole(action);
                    Memo executor =
                        new Memo(action.Executor.Owner!.Id, InfoType.EXECUTOR_INVESTIGATE_ROLE_POSTPONE, Target: investigatedRole);
                    postponedMemos.Add(executor);
                }
            }

            // 6. Process Kill (Fire) Actions
            IEnumerable<ActionLog> fireActions = logs.Where(action => action.Action == ActionType.KILL);
            foreach(ActionLog action in fireActions)
            {
                if(!action.Success)
                {
                    Memo executorFireImmune = new Memo(action.Executor.Owner!.Id, InfoType.EXECUTOR_FIRE_IMMUNE);
                    privateMemos.Add(executorFireImmune);
                }
                else if(action.Executor == action.Target)
                {
                    bool swapHappened = logs.Any(log => log.Action == ActionType.SWAP && log.Target == action.Executor);
                    if(swapHappened)
                    {
                        publicNews.Add(InfoType.ALL_SWAP_INCEDENT);
                    }
                    else
                    {
                        Memo targetSuicide = new Memo(action.Target.Owner!.Id, InfoType.TARGET_SUICIDE);
                        privateMemos.Add(targetSuicide);

                        publicNews.Add(InfoType.ALL_SUICIDE);
                    }
                }
                else if(action.Executor is MasterOfCompromising)
                {
                    Memo targetSyndicateMaster = new Memo(action.Target.Owner!.Id, InfoType.TARGET_SYNDICATE_MASTER_FIRE);
                    privateMemos.Add(targetSyndicateMaster);

                    publicNews.Add(InfoType.ALL_SYNDICATE_MASTER_FIRE);
                }
                else if(action.Executor is AnticrisisManager)
                {
                    Memo targetAnticrisisManager = new Memo(action.Target.Owner!.Id, InfoType.TARGET_ANTICRISIS_FIRE);
                    privateMemos.Add(targetAnticrisisManager);

                    publicNews.Add(InfoType.ALL_ANTICRISIS_FIRE);
                }
                else if(action.Executor is Raider)
                {
                    Memo targetRaider = new Memo(action.Target.Owner!.Id, InfoType.TARGET_RAIDER_FIRE);
                    privateMemos.Add(targetRaider);

                    publicNews.Add(InfoType.ALL_RAIDER_FIRE);
                }
            }

            // 7. Process Protect Actions
            IEnumerable<ActionLog> protectActions = logs.Where(log => log.Action == ActionType.PROTECT);
            foreach(ActionLog action in protectActions)
            {
                if(action.Success)
                {
                    Memo executorProtect = new Memo(action.Executor.Owner!.Id, InfoType.EXECUTOR_PROTECT);
                    privateMemos.Add(executorProtect);

                    Memo targetProtect = new Memo(action.Target.Owner!.Id, InfoType.TARGET_PROTECT);
                    privateMemos.Add(targetProtect);
                }
            }

            // 8. Process Ressurection Actions
            IEnumerable<ActionLog> ressurectActions = logs.Where(log => log.Action == ActionType.RESSURECT);
            foreach(ActionLog action in ressurectActions)
            {
                if(action.Success)
                {
                    Memo targetRessurect = new Memo(action.Target.Owner!.Id, InfoType.TARGET_RESSURECT);
                    privateMemos.Add(targetRessurect);

                    publicNews.Add(InfoType.ALL_RESURRECT);
                }
            }

            // 9. Process Ping Actions
            IEnumerable<ActionLog> pingActions = logs.Where(log => log.Action == ActionType.PING);
            foreach(ActionLog action in pingActions)
            {
                if(action.Success && action.Parameter is not null)
                {
                    Memo executorPing = new Memo(action.Executor.Owner!.Id, InfoType.EXECUTOR_PING_SENT);
                    privateMemos.Add(executorPing);

                    PingType ping = (PingType)action.Parameter;
                    InfoType info = ping switch
                    {
                        PingType.HELP => InfoType.TARGET_PING_HELP,
                        PingType.WARNING => InfoType.TARGET_PING_WARNING,
                        PingType.STATUS => InfoType.TARGET_PING_STATUS,
                        PingType.COFFEE => InfoType.TARGET_PING_COFFEE,
                        _ => throw new InvalidEnumArgumentException()
                    };

                    Memo targetPing = new Memo(action.Target.Owner!.Id, info);
                    privateMemos.Add(targetPing);
                }
            }

            return new PostmanPresenter
            {
                PublicNews = publicNews,
                PrivateMemos = privateMemos,
                PostponedMemos = postponedMemos
            };
        }
    }
}