export const projectPlayerSelfState = dto => {
    const role = dto.role ?? dto.Role;
    const isFired = dto.isFired ?? dto.IsFired;
    const tokens = dto.tokens ?? dto.Tokens;
    return {
        role: Number(role),
        isFired: !Boolean(isFired),
        tokens: tokens == null ? null : Number(tokens)
    };
};
