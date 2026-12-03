using GameLogic.ParanoiaCorp.Roles;
using WebServer.Shared.Attributes;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Shared.ParanoiaCorp.Model
{
    public enum RoleSignature : byte
    {
        [RoleType(typeof(MasterOfCompromising))]
        [LocalizedDescription(nameof(MasterOfCompromising), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(MasterOfCompromising), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(MasterOfCompromising), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(MasterOfCompromising), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        MASTER_OF_COMPROMISING,

        [RoleType(typeof(Spy))]
        [LocalizedDescription(nameof(Spy), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Spy), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Spy), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Spy), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        SPY,

        [RoleType(typeof(Hacker))]
        [LocalizedDescription(nameof(Hacker), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Hacker), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Hacker), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Hacker), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        HACKER,

        [RoleType(typeof(ShadowDirector))]
        [LocalizedDescription(nameof(ShadowDirector), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(ShadowDirector), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(ShadowDirector), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(ShadowDirector), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        SHADOW_DIRECTOR,

        [RoleType(typeof(GeneralDirector))]
        [LocalizedDescription(nameof(GeneralDirector), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(GeneralDirector), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(GeneralDirector), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(GeneralDirector), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        GENERAL_DIRECTOR,

        [RoleType(typeof(Clerk))]
        [LocalizedDescription(nameof(Clerk), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Clerk), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Clerk), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Clerk), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        CLERK,

        [RoleType(typeof(SecuritySpecialist))]
        [LocalizedDescription(nameof(SecuritySpecialist), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(SecuritySpecialist), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(SecuritySpecialist), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(SecuritySpecialist), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        SECURITY_SPECIALIST,

        [RoleType(typeof(Auditor))]
        [LocalizedDescription(nameof(Auditor), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Auditor), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Auditor), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Auditor), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        AUDITOR,

        [RoleType(typeof(HRManager))]
        [LocalizedDescription(nameof(HRManager), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(HRManager), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(HRManager), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(HRManager), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        HR_MANAGER,

        [RoleType(typeof(SystemAdministrator))]
        [LocalizedDescription(nameof(SystemAdministrator), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(SystemAdministrator), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(SystemAdministrator), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(SystemAdministrator), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        SYSTEM_ADMINISTRATOR,

        [RoleType(typeof(AnticrisisManager))]
        [LocalizedDescription(nameof(AnticrisisManager), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(AnticrisisManager), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(AnticrisisManager), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(AnticrisisManager), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        ANTICRISIS_MANAGER,

        [RoleType(typeof(Intern))]
        [LocalizedDescription(nameof(Intern), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Intern), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Intern), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Intern), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        INTERN,

        [RoleType(typeof(ScrumMaster))]
        [LocalizedDescription(nameof(ScrumMaster), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(ScrumMaster), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(ScrumMaster), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(ScrumMaster), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        SCRUM_MASTER,

        [RoleType(typeof(Shareholder))]
        [LocalizedDescription(nameof(Shareholder), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Shareholder), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Shareholder), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Shareholder), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        SHAREHOLDER,

        [RoleType(typeof(LayoffCandidate))]
        [LocalizedDescription(nameof(LayoffCandidate), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(LayoffCandidate), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(LayoffCandidate), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(LayoffCandidate), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        LAYOFF_CANDIDATE,

        [RoleType(typeof(StartupFounder))]
        [LocalizedDescription(nameof(StartupFounder), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(StartupFounder), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(StartupFounder), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(StartupFounder), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        STARUP_FOUNDER,

        [RoleType(typeof(Evangelist))]
        [LocalizedDescription(nameof(Evangelist), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Evangelist), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Evangelist), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Evangelist), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        EVANGELIST,

        [RoleType(typeof(Raider))]
        [LocalizedDescription(nameof(Raider), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Raider), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Raider), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Raider), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        RAIDER,

        [RoleType(typeof(PoliticalStrategist))]
        [LocalizedDescription(nameof(PoliticalStrategist), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(PoliticalStrategist), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(PoliticalStrategist), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(PoliticalStrategist), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        POLITICAL_STRATEGIST,

        [RoleType(typeof(Outsourcer))]
        [LocalizedDescription(nameof(Outsourcer), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(Outsourcer), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(Outsourcer), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(Outsourcer), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        OUTSOURCER,

        [RoleType(typeof(AlumniManager))]
        [LocalizedDescription(nameof(AlumniManager), typeof(RoleNames), Localize = RoleLocalize.NAME)]
        [LocalizedDescription(nameof(AlumniManager), typeof(RoleDescriptions), Localize = RoleLocalize.DESCRIPTION)]
        [LocalizedDescription(nameof(AlumniManager), typeof(RoleAbility), Localize = RoleLocalize.ABILITY)]
        [LocalizedDescription(nameof(AlumniManager), typeof(RoleTactic), Localize = RoleLocalize.TACTIC)]
        ALUMNI_MANAGER
    }
}