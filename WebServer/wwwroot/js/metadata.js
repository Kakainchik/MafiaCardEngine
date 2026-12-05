export const MetadataReady = (async () => {
    const enumNames = [
        'GameSignature', 'GameStatus', 'ChatScope', 'SubmitPlayerAction',
        'GameStage', 'InfoType', 'RoleSignature', 'Team', 'ExecutorType'
    ];
    const responses = await Promise.all(enumNames.map(async name => {
        const response = await fetch(`/api/metadata/${name}`);
        if (!response.ok) throw new Error('metadataUnavailable');
        return response.json();
    }));
    const metadata = Object.fromEntries(enumNames.map((name, index) => [name, Object.freeze(responses[index])]));
    for (const name of enumNames) {
        metadata[`${name}Names`] = Object.freeze(
            Object.fromEntries(Object.entries(metadata[name]).map(([key, value]) => [Number(value), key]))
        );
    }
    Object.assign(window, metadata);
    window.MetadataReady = Promise.resolve(metadata);
    return metadata;
})();