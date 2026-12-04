using ExecutorType = GameLogic.Attributes.ExecutorType;
using GameLogic.ParanoiaCorp.Attributes;

namespace WebServer.Shared.ParanoiaCorp.Model
{
    public readonly record struct EndGameHistoryDTO
    {
        public readonly record struct OvertimeHistory
        {
            public required long Executor { get; init; }
            public readonly RoleSignature ExecutorRole { get; init; }
            public required long[] Targets { get; init; }
        }

        public readonly record struct RoundHistory
        {
            public readonly int FiscalDay { get; init; }
            public readonly long? FiredPlayer { get; init; }
            public readonly long[]? CandidatesForFiring { get; init; }
            public readonly OvertimeHistory[] OvertimeActions { get; init; }
        }

        public required Team? Winner { get; init; }
        public required RoundHistory[] Rounds { get; init; }
    }

    public record class BoardDataDTO
    {
        public required long[] Candidates { get; init; }
        public required int VetoLeft { get; init; }
        public required bool CanSkip { get; init; }
    }

    public record class InitialGameStateDTO
    {
        public required int SessionId { get; init; }
        public required long HostId { get; init; }
        public required long GeneralDirectorId { get; init; }
    }

    public record class ReadinessDTO
    {
        public required int PlayersReady { get; init; }
        public required int TotalPlayers { get; init; }
    }

    public record class GameStateDTO
    {
        public required int FiscalDay { get; init; }
        public required GameStage Stage { get; init; }
        public required long GeneralDirectorId { get; init; }
        public required PlayerStateDTO[] Players { get; init; }
    }

    public record class PlayerStateDTO
    {
        public required long Id { get; init; }
        public required bool IsFired { get; init; }
    }

    public record class PlayerSelfStateDTO
    {
        public required RoleSignature Role { get; init; }
        public required bool IsFired { get; init; }
        public int? Tokens { get; init; }
    }

    public record class RoleMetadataDTO
    {
        public required ExecutorType ExecutorType { get; init; }
        public required Team Team { get; init; }
        public required ChatScopeDTO[] ChatScopes { get; init; }
    }

    public record class ChatScopeDTO
    {
        public required ChatScope ChatScope { get; init; }
        public required bool IsReadOnly { get; init; }
    }

    public record class RoleDisplayDataDTO
    {
        public required RoleSignature Signature { get; init; }
        public required bool IsUnique { get; init; }
        public required string Name { get; init; }
        public required string Faction { get; init; }
        public required string Description { get; init; }
        public required string Ability { get; init; }
        public required string Tactic { get; init; }
    }
}