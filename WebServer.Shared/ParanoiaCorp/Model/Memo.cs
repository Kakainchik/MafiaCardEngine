namespace WebServer.Shared.ParanoiaCorp.Model
{
    public readonly record struct Memo(long Receiver,
        InfoType Info,
        RoleSignature? Target = null);

    public record class PostmanPresenter
    {
        public required IList<InfoType> PublicNews { get; init; }
        public required IList<Memo> PrivateMemos { get; init; }
        public required IList<Memo> PostponedMemos { get; init; }
    }

    public enum InfoType : short
    {
        ALL_SWAP_INCEDENT,
        ALL_SUICIDE,
        ALL_SYNDICATE_MASTER_FIRE,
        ALL_RAIDER_FIRE,
        ALL_ANTICRISIS_FIRE,
        ALL_RESURRECT,

        EXECUTOR_STARTUP_FOUNDER_RECRUIT_SUCCESS,
        EXECUTOR_STARTUP_FOUNDER_RECRUIT_FAIL,
        EXECUTOR_SHADOW_DIRECTOR_RECRUIT_SUCCESS,
        EXECUTOR_SHADOW_DIRECTOR_RECRUIT_FAIL,
        EXECUTOR_DETECT_DANGEROUS,
        EXECUTOR_DETECT_PEACEFUL,
        EXECUTOR_INVESTIGATE_ROLE,
        EXECUTOR_INVESTIGATE_ROLE_POSTPONE,
        EXECUTOR_FIRE_IMMUNE,
        EXECUTOR_CONTROL,
        EXECUTOR_PROTECT,
        EXECUTOR_PING_SENT,

        TARGET_STARTUP_FOUNDER_RECRUIT_SUCCESS,
        TARGET_STARTUP_FOUNDER_RECRUIT_FAIL,
        TARGET_SHADOW_DIRECTOR_RECRUIT_SUCCESS,
        TARGET_SHADOW_DIRECTOR_RECRUIT_FAIL,
        TARGET_SWAP,
        TARGET_BLOCK,
        TARGET_BLOCK_OTHER_BLOCKER,
        TARGET_BLOCK_SELF,
        TARGET_PROTECT,
        TARGET_SYNDICATE_MASTER_FIRE,
        TARGET_RAIDER_FIRE,
        TARGET_ANTICRISIS_FIRE,
        TARGET_SUICIDE,
        TARGET_RESSURECT,
        TARGET_CONTROL,
        TARGET_PING_HELP,
        TARGET_PING_WARNING,
        TARGET_PING_STATUS,
        TARGET_PING_COFFEE,
    }
}