const RolePortraits = {
    key(roleKey) {
        const key = /^\d+$/.test(String(roleKey)) ? window.RoleSignatureNames?.[Number(roleKey)] : String(roleKey);
        return key && /^[A-Z0-9_]+$/.test(key) ? key : null;
    },
    url(roleKey) {
        const key = this.key(roleKey);
        return key ? `/img/roles/${key}.webp` : null;
    }
};

window.RolePortraits = RolePortraits;