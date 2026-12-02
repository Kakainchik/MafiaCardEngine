namespace WebServer.Shared.ParanoiaCorp.Model
{
    public sealed record class LobbySettings(IDictionary<RoleSignature, int> RolePool);

    public record class SettingsValidation
    {
        public required bool MinEmployeesValid { get; init; }
        public required bool HeadcountMatch { get; init; }
        public required bool MinFactionsValid { get; init; }
        public required bool GeneralDirectorValid { get; init; }

        public bool ValidationPassed => MinEmployeesValid
            && HeadcountMatch
            && MinFactionsValid
            && GeneralDirectorValid;
    }
}