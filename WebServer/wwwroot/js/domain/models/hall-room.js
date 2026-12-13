export const projectHallRoom = dto => ({
    id: Number(dto.id),
    title: dto.title ?? '',
    description: dto.description ?? '',
    fullness: Number(dto.fullness ?? dto.playerCount ?? dto.players ?? 0),
    maxSeats: Number(dto.maxSeats ?? dto.seats ?? 0),
    isFull: Boolean(dto.isFull ?? (Number(dto.fullness ?? 0) >= Number(dto.maxSeats ?? 0))),
    allowJoin: Boolean(dto.allowJoin ?? dto.AllowJoin ?? true),
    hostNickname: dto.host?.nickname ?? '',
    game: Number(dto.game)
});