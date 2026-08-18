import { AiAssistantWidget } from './ai-assistant-widget.js';
import { refreshCartBadge } from './ui-utils.js';
/**
 * Wires up the elements that are common to every page: the cart badge count
 * and the floating AI assistant widget. Each page's own script (home.ts,
 * plp.ts, etc.) imports and calls this once on load, then does its
 * page-specific rendering.
 */
export function bootstrapShell() {
    void refreshCartBadge();
    const navSearchForm = document.querySelector('[data-nav-search-form]');
    navSearchForm?.addEventListener('submit', (e) => {
        e.preventDefault();
        const input = navSearchForm.querySelector('input');
        const term = input?.value?.trim();
        window.location.href = term ? `/products.html?search=${encodeURIComponent(term)}` : '/products.html';
    });
    return new AiAssistantWidget('ai-widget-root');
}
//# sourceMappingURL=shell.js.map