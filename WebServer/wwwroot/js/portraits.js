const RolePortraits = {
    photoHtml(roleKey, cls = 'role-photo') {
        const key = /^\d+$/.test(String(roleKey))
            ? window.RoleSignatureNames?.[roleKey]
            : String(roleKey);
        if (!key || !/^[A-Z0-9_]+$/.test(key)) return '';
        return `<img class="${cls}" src="/img/roles/${key}.webp" alt="" loading="lazy" decoding="async">`;
    },
};