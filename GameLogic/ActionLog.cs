using GameLogic.Interfaces;

namespace GameLogic
{
    public record class ActionLog
    {
        public required ActionType Action { get; init; }
        public required ITarget Executor { get; init; }
        public required ITarget Target { get; init; }
        public required bool Success { get; init; }
        public object? Parameter { get; init; }
    }
}