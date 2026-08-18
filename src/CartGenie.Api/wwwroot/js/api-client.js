const SESSION_STORAGE_KEY = 'cartgenie_session_id';
/**
 * There's no authentication yet, so the cart and AI chat session are keyed
 * by a per-browser anonymous session id, generated once and persisted in
 * localStorage. Every request sends it via the X-Session-Id header.
 */
function getOrCreateSessionId() {
    let id = localStorage.getItem(SESSION_STORAGE_KEY);
    if (!id) {
        id = crypto.randomUUID ? crypto.randomUUID() : `sess-${Date.now()}-${Math.random().toString(36).slice(2)}`;
        localStorage.setItem(SESSION_STORAGE_KEY, id);
    }
    return id;
}
async function request(path, options = {}) {
    const response = await fetch(`/api${path}`, {
        ...options,
        headers: {
            'Content-Type': 'application/json',
            'X-Session-Id': getOrCreateSessionId(),
            ...(options.headers ?? {}),
        },
    });
    if (!response.ok) {
        const text = await response.text().catch(() => '');
        throw new Error(`Request to ${path} failed (${response.status}): ${text}`);
    }
    return response.json();
}
export const api = {
    products: {
        search(params) {
            const query = new URLSearchParams();
            Object.entries(params).forEach(([key, value]) => {
                if (value !== undefined && value !== '')
                    query.set(key, String(value));
            });
            return request(`/products?${query.toString()}`);
        },
        getById(id) {
            return request(`/products/${id}`);
        },
        getRelated(id) {
            return request(`/products/${id}/related`);
        },
    },
    cart: {
        get() {
            return request('/cart');
        },
        add(productId, quantity, recommendationReason) {
            return request('/cart/add', {
                method: 'POST',
                body: JSON.stringify({ productId, quantity, recommendationReason: recommendationReason ?? null }),
            });
        },
        addMultiple(items) {
            return request('/cart/add-multiple', {
                method: 'POST',
                body: JSON.stringify({ items }),
            });
        },
        update(productId, quantity) {
            return request('/cart/update', {
                method: 'POST',
                body: JSON.stringify({ productId, quantity }),
            });
        },
        remove(productId) {
            return request('/cart/remove', {
                method: 'POST',
                body: JSON.stringify({ productId }),
            });
        },
    },
    ai: {
        chat(message) {
            return request('/ai/chat', {
                method: 'POST',
                body: JSON.stringify({ message }),
            });
        },
        getSamplePrompts() {
            return request('/ai/sample-prompts');
        },
    },
    orders: {
        place(req) {
            return request('/orders', {
                method: 'POST',
                body: JSON.stringify(req),
            });
        },
        getHistory() {
            return request('/orders');
        },
        getById(id) {
            return request(`/orders/${id}`);
        },
    },
    admin: {
        getProducts() {
            return request('/admin/products');
        },
        updateInventory(productId, price, stockQuantity, isActive) {
            return request(`/admin/products/${productId}/inventory`, {
                method: 'POST',
                body: JSON.stringify({ price, stockQuantity, isActive }),
            });
        },
        getSyncConfig() {
            return request('/admin/sync/config');
        },
        updateSyncConfig(config) {
            return request('/admin/sync/config', {
                method: 'POST',
                body: JSON.stringify(config),
            });
        },
        testConnection(connectionString) {
            return request('/admin/sync/test-connection', {
                method: 'POST',
                body: JSON.stringify({ connectionString }),
            });
        },
        runSync() {
            return request('/admin/sync/run', {
                method: 'POST',
            });
        },
    },
};
//# sourceMappingURL=api-client.js.map