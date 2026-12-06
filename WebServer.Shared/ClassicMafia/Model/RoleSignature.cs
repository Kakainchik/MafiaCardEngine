using GameLogic.ClassicMafia.Roles;
using WebServer.Shared.Attributes;

namespace WebServer.Shared.ClassicMafia.Model
{
    public enum RoleSignature : byte
    {
        [RoleType(typeof(Citizen))]
        CITIZEN = 0,

        [RoleType(typeof(Cursed))]
        CURSED = 1,

        [RoleType(typeof(Detective))]
        DETECTIVE = 2,

        [RoleType(typeof(Doctor))]
        DOCTOR = 3,

        [RoleType(typeof(Driver))]
        DRIVER = 4,

        [RoleType(typeof(Mason))]
        MASON = 5,

        [RoleType(typeof(Policeman))]
        POLICEMAN = 6,

        [RoleType(typeof(Prostitute))]
        PROSTITUTE = 7,

        [RoleType(typeof(Recruit))]
        RECRUIT = 8,

        [RoleType(typeof(Vigilante))]
        VIGILANTE = 9,

        [RoleType(typeof(Counselor))]
        COUNSELOR = 10,

        [RoleType(typeof(Godfather))]
        GODFATHER = 11,

        [RoleType(typeof(Mafia))]
        MAFIA = 12,

        [RoleType(typeof(Surgeon))]
        SURGEON = 13,

        [RoleType(typeof(Whore))]
        WHORE = 14,

        [RoleType(typeof(Cultist))]
        CULTIST = 15,

        [RoleType(typeof(CultusLeader))]
        CULTUS_LEADER = 16,

        [RoleType(typeof(SerialKiller))]
        SERIAL_KILLER = 17,

        [RoleType(typeof(Terrorist))]
        TERRORIST = 18,

        [RoleType(typeof(Witch))]
        WITCH = 19,

        [RoleType(typeof(Psychic))]
        PSYCHIC = 20,

        [RoleType(typeof(Zombie))]
        ZOMBIE = 21
    }
}