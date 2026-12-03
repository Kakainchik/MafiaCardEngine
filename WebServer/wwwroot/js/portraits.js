const RolePortraits = {
    photoHtml(roleKey, cls = 'role-photo') {
        return `<img class="${cls}" src="/img/roles/${roleKey}.webp" alt="" loading="lazy" decoding="async">`;
    },
};