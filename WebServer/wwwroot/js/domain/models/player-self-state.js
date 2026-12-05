export const projectPlayerSelfState = dto => ({
    role: Number(dto.role),
    isFired: !Boolean(dto.isFired),
    tokens: dto.tokens == null ? null : Number(dto.tokens)
});