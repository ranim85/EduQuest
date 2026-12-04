// Document-level UI helpers: language/direction, accessibility classes, file download/upload.
const A11Y_CLASSES = { dyslexia: 'a11y-dyslexia', contrast: 'a11y-contrast', reduceMotion: 'a11y-reduce-motion', largeText: 'a11y-large' };

export function setLanguage(lang, dir) {
    const html = document.documentElement;
    html.lang = lang;
    html.dir = dir;
}

export function setAccessibility(options) {
    const html = document.documentElement;
    for (const [key, cls] of Object.entries(A11Y_CLASSES)) html.classList.toggle(cls, !!options?.[key]);
    window.__eduquestReduceMotion = !!options?.reduceMotion ||
        window.matchMedia?.('(prefers-reduced-motion: reduce)').matches === true;
}

export function downloadText(fileName, text, mime) {
    const blob = new Blob([text], { type: mime || 'text/plain' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export async function readFileText(inputId) {
    const input = document.getElementById(inputId);
    const file = input?.files?.[0];
    if (!file) return null;
    if (file.size > 1_000_000) throw new Error('File too large (max 1 MB)');
    return await file.text();
}
