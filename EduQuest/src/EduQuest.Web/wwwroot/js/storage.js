// Thin wrapper around localStorage, imported as a JS module from Blazor.
export function get(key) {
    try { return window.localStorage.getItem(key); } catch { return null; }
}

export function set(key, value) {
    try { window.localStorage.setItem(key, value); } catch { /* private mode / quota */ }
}

export function remove(key) {
    try { window.localStorage.removeItem(key); } catch { /* ignore */ }
}
