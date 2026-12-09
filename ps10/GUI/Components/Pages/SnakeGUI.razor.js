// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
const handlers = new WeakMap();
const movementKeys = new Set([
    'w', 'a', 's', 'd', 'arrowup', 'arrowdown', 'arrowleft', 'arrowright'
]);

export async function loadImages(...images) {
    await Promise.all(images.map(image => image.decode()));
}

export function registerKeyboard(area, instance) {
    unregisterKeyboard(area);
    if (!area.isConnected) return;

    const handler = event => {
        if (!area.isConnected) {
            unregisterKeyboard(area);
            return;
        }
        const target = event.target;
        // Preserve normal editing and navigation within form controls.
        if (target instanceof HTMLElement &&
            (target.closest('input, textarea, select, [contenteditable]:not([contenteditable="false"])') || target.isContentEditable))
            return;

        const key = event.key.toLowerCase();
        if (!movementKeys.has(key)) return;

        // Suppress scrolling even when the canvas does not have focus,
        // including repeated arrow-key events.
        if (key.startsWith('arrow')) event.preventDefault();
        if (event.repeat || event.isComposing || event.ctrlKey || event.metaKey || event.altKey)
            return;
        if (target instanceof HTMLElement && target.closest('button')) return;

        // C# maps the key to a MovementCommand; the controller serializes it.
        instance.invokeMethodAsync('HandleKeyPress', event.key).catch(error => console.debug('Snake keyboard interop unavailable:', error));
    };
    const focus = () => area.focus({ preventScroll: true });
    const cleanup = event => {
        if (!event?.persisted) {
            // Best effort only: the Blazor circuit may already be unavailable.
            instance.invokeMethodAsync('HandlePageClosing').catch(() => {});
            unregisterKeyboard(area);
        }
    };
    // Blazor disposal interop may be unavailable after navigation or circuit loss.
    const observer = new MutationObserver(() => {
        if (!area.isConnected) cleanup();
    });
    handlers.set(area, { handler, focus, cleanup, observer });
    document.addEventListener('keydown', handler);
    area.addEventListener('pointerdown', focus);
    window.addEventListener('pagehide', cleanup);
    observer.observe(document.documentElement, { childList: true, subtree: true });
}

export function unregisterKeyboard(area) {
    const entry = handlers.get(area);
    if (!entry) return;
    document.removeEventListener('keydown', entry.handler);
    area.removeEventListener('pointerdown', entry.focus);
    window.removeEventListener('pagehide', entry.cleanup);
    entry.observer.disconnect();
    handlers.delete(area);
}
