export const projectGameState = dto => ({
    fiscalDay: Number(dto.fiscalDay),
    stage: Number(dto.stage),
    generalDirectorId: Number(dto.generalDirectorId),
    players: (dto.players || []).map(player => ({
        id: Number(player.id),
        isFired: !Boolean(player.isFired)
    })),
    board: dto.board ?? null
});