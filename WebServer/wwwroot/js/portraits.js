// Paranoia Corp - Ink-and-Gouache Role Portraits with Venetian Blinds Shadows
// Mid-Century Corporate Noir Silhouette Art

const RolePortraits = {
    // Common Venetian Blinds Shadow Pattern
    getBlindsOverlay() {
        return `
      <g opacity="0.32" fill="#0b1116">
        <polygon points="0,0 260,30 260,52 0,22" />
        <polygon points="0,50 260,80 260,102 0,72" />
        <polygon points="0,100 260,130 260,152 0,122" />
        <polygon points="0,150 260,180 260,202 0,172" />
        <polygon points="0,200 260,230 260,252 0,222" />
        <polygon points="0,250 260,280 260,302 0,272" />
      </g>
    `;
    },

    PHOTOS: new Set(['GENERAL_DIRECTOR', 'CLERK', 'SECURITY_SPECIALIST', 'AUDITOR', 'HR_MANAGER', 'SYSTEM_ADMINISTRATOR', 'ANTICRISIS_MANAGER', 'INTERN', 'SCRUM_MASTER', 'SHAREHOLDER', 'LAYOFF_CANDIDATE', 'MASTER_OF_COMPROMISING', 'SPY', 'HACKER', 'SHADOW_DIRECTOR', 'STARUP_FOUNDER', 'EVANGELIST', 'RAIDER', 'POLITICAL_STRATEGIST', 'OUTSOURCER', 'ALUMNI_MANAGER']),

    photoHtml(roleKey, cls = 'role-photo') {
        return `<img class="${cls}" src="/img/roles/${roleKey}.webp" alt="" loading="lazy" decoding="async">`;
    },

    getPortraitSvg(roleKey, factionColor = '#0d9488') {
        if (this.PHOTOS.has(roleKey)) return this.photoHtml(roleKey, 'portrait-photo');
        const generator = this[roleKey] || this.DEFAULT;
        return generator(factionColor, this.getBlindsOverlay());
    },
};