using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Shared.ParanoiaCorp.Contracts
{
    public abstract record class PlayerActionRequest(SubmitPlayerAction ActionType);

    public sealed record class SimplePlayerActionRequest(SubmitPlayerAction ActionType)
        : PlayerActionRequest(ActionType);

    public sealed record class SelectCandidateRequest(long TargetId) 
        : PlayerActionRequest(SubmitPlayerAction.DIRECTOR_SELECT_CANDIDATE);

    public sealed record class OvertimeActionRequest(long[] TargetIds)
        : PlayerActionRequest(SubmitPlayerAction.OVERTIME_ACTION);

    public sealed record class ParameterizedOvertimeActionRequest(long[] TargetIds, int SelectedAbility)
        : PlayerActionRequest(SubmitPlayerAction.OVERTIME_ACTION);
}