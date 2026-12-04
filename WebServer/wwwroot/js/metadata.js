const MetadataReady = (async () => {
    const enumNames = [
        'GameSignature', 'GameStatus', 'ChatScope', 'SubmitPlayerAction',
        'GameStage', 'InfoType', 'RoleSignature', 'Team', 'ExecutorType'
    ];
    const responses = await Promise.all(enumNames.map(async name => {
        const response = await fetch(`/api/metadata/${name}`);
        if (!response.ok) {
            throw new Error(`Error while downloading metadata (${name}): ${response.status}`);
        }
        return response.json();
    }));

    const metadata = Object.fromEntries(enumNames.map((name, index) => [name, Object.freeze(responses[index])]));
    for (const name of enumNames) {
        metadata[`${name}Names`] = Object.freeze(
            Object.fromEntries(Object.entries(metadata[name]).map(([key, value]) => [value, key]))
        );
    }
    Object.assign(window, metadata);
    return metadata;
})();