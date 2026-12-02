window.sanaeeGoBack = function (fallbackUrl) {
    if (window.history.length > 1) {
        window.history.back();
    } else {
        window.location.href = fallbackUrl || "/";
    }
};

window.sanaeePickFile = function (id) {
    const el = document.getElementById(id);
    if (el) el.click();
};

window.sanaeeMediaDuration = function (bytesBase64, mime) {
    return new Promise((resolve) => {
        try {
            const bin = atob(bytesBase64);
            const bytes = new Uint8Array(bin.length);
            for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
            const blob = new Blob([bytes], { type: mime || 'audio/mpeg' });
            const url = URL.createObjectURL(blob);
            const el = document.createElement((mime || '').startsWith('video') ? 'video' : 'audio');
            el.preload = 'metadata';
            el.onloadedmetadata = () => {
                const d = Math.max(1, Math.round(el.duration || 0));
                URL.revokeObjectURL(url);
                resolve(d);
            };
            el.onerror = () => {
                URL.revokeObjectURL(url);
                resolve(1);
            };
            el.src = url;
        } catch (e) {
            resolve(1);
        }
    });
};