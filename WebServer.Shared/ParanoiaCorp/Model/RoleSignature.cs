using GameLogic.ParanoiaCorp.Roles;
using WebServer.Shared.Attributes;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Shared.ParanoiaCorp.Model
{
    public enum RoleSignature : byte
    {
        [RoleType(typeof(MasterOfCompromising))]
        [LocalizedDescription(nameof(MasterOfCompromising), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(MasterOfCompromising), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        MASTER_OF_COMPROMISING,

        [RoleType(typeof(Spy))]
        [LocalizedDescription(nameof(Spy), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Spy), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        SPY,

        [RoleType(typeof(Hacker))]
        [LocalizedDescription(nameof(Hacker), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Hacker), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        HACKER,

        [RoleType(typeof(ShadowDirector))]
        [LocalizedDescription(nameof(ShadowDirector), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(ShadowDirector), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        SHADOW_DIRECTOR,

        [RoleType(typeof(GeneralDirector))]
        [LocalizedDescription(nameof(GeneralDirector), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(GeneralDirector), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        GENERAL_DIRECTOR,

        [RoleType(typeof(Clerk))]
        [LocalizedDescription(nameof(Clerk), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Clerk), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        CLERK,

        [RoleType(typeof(SecuritySpecialist))]
        [LocalizedDescription(nameof(SecuritySpecialist), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(SecuritySpecialist), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        SECURITY_SPECIALIST,

        [RoleType(typeof(Auditor))]
        [LocalizedDescription(nameof(Auditor), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Auditor), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        AUDITOR,

        [RoleType(typeof(HRManager))]
        [LocalizedDescription(nameof(HRManager), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(HRManager), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        HR_MANAGER,

        [RoleType(typeof(SystemAdministrator))]
        [LocalizedDescription(nameof(SystemAdministrator), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(SystemAdministrator), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        SYSTEM_ADMINISTRATOR,

        [RoleType(typeof(AnticrisisManager))]
        [LocalizedDescription(nameof(AnticrisisManager), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(AnticrisisManager), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        ANTICRISIS_MANAGER,

        [RoleType(typeof(Intern))]
        [LocalizedDescription(nameof(Intern), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Intern), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        INTERN,

        [RoleType(typeof(ScrumMaster))]
        [LocalizedDescription(nameof(ScrumMaster), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(ScrumMaster), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        SCRUM_MASTER,

        [RoleType(typeof(Shareholder))]
        [LocalizedDescription(nameof(Shareholder), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Shareholder), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        SHAREHOLDER,

        [RoleType(typeof(LayoffCandidate))]
        [LocalizedDescription(nameof(LayoffCandidate), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(LayoffCandidate), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        LAYOFF_CANDIDATE,

        [RoleType(typeof(StartupFounder))]
        [LocalizedDescription(nameof(StartupFounder), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(StartupFounder), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        STARUP_FOUNDER,

        [RoleType(typeof(Evangelist))]
        [LocalizedDescription(nameof(Evangelist), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Evangelist), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        EVANGELIST,

        [RoleType(typeof(Raider))]
        [LocalizedDescription(nameof(Raider), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Raider), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        RAIDER,

        [RoleType(typeof(PoliticalStrategist))]
        [LocalizedDescription(nameof(PoliticalStrategist), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(PoliticalStrategist), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        POLITICAL_STRATEGIST,

        [RoleType(typeof(Outsourcer))]
        [LocalizedDescription(nameof(Outsourcer), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(Outsourcer), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        OUTSOURCER,

        [RoleType(typeof(AlumniManager))]
        [LocalizedDescription(nameof(AlumniManager), typeof(RoleNames), Locilize = RoleLocilize.NAME)]
        [LocalizedDescription(nameof(AlumniManager), typeof(RoleDescriptions), Locilize = RoleLocilize.DESCRIPTION)]
        ALUMNI_MANAGER
    }
}