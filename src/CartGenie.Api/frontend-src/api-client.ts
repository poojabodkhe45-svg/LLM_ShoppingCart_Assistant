import type {
  ProductDto,
  ProductSearchResultDto,
  CartDto,
  ChatResponseDto,
  SamplePromptDto,
  OrderDto,
  PlaceOrderRequest,
  InventorySyncConfigDto,
  SyncResultDto,
} from './types.js';

const SESSION_STORAGE_KEY = 'cartgenie_session_id';

/**
 * There's no authentication yet, so the cart and AI chat session are keyed
 * by a per-browser anonymous session id, generated once and persisted in
 * localStorage. Every request sends it via the X-Session-Id header.
 */
function getOrCreateSessionId(): string {
  let id = localStorage.getItem(SESSION_STORAGE_KEY);
  if (!id) {
    id = (crypto as any).randomUUID ? crypto.randomUUID() : `sess-${Date.now()}-${Math.random().toString(36).slice(2)}`;
    localStorage.setItem(SESSION_STORAGE_KEY, id);
  }
  return id;
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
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

  return response.json() as Promise<T>;
}

export const api = {
  products: {
    search(params: Record<string, string | number | undefined>): Promise<ProductSearchResultDto> {
      const query = new URLSearchParams();
      Object.entries(params).forEach(([key, value]) => {
        if (value !== undefined && value !== '') query.set(key, String(value));
      });
      return request<ProductSearchResultDto>(`/products?${query.toString()}`);
    },
    getById(id: number): Promise<ProductDto> {
      return request<ProductDto>(`/products/${id}`);
    },
    getRelated(id: number): Promise<ProductDto[]> {
      return request<ProductDto[]>(`/products/${id}/related`);
    },
  },

  cart: {
    get(): Promise<CartDto> {
      return request<CartDto>('/cart');
    },
    add(productId: number, quantity: number, recommendationReason?: string): Promise<CartDto> {
      return request<CartDto>('/cart/add', {
        method: 'POST',
        body: JSON.stringify({ productId, quantity, recommendationReason: recommendationReason ?? null }),
      });
    },
    addMultiple(items: { productId: number; quantity: number; recommendationReason?: string }[]): Promise<CartDto> {
      return request<CartDto>('/cart/add-multiple', {
        method: 'POST',
        body: JSON.stringify({ items }),
      });
    },
    update(productId: number, quantity: number): Promise<CartDto> {
      return request<CartDto>('/cart/update', {
        method: 'POST',
        body: JSON.stringify({ productId, quantity }),
      });
    },
    remove(productId: number): Promise<CartDto> {
      return request<CartDto>('/cart/remove', {
        method: 'POST',
        body: JSON.stringify({ productId }),
      });
    },
  },

  ai: {
    chat(message: string): Promise<ChatResponseDto> {
      return request<ChatResponseDto>('/ai/chat', {
        method: 'POST',
        body: JSON.stringify({ message }),
      });
    },
    getSamplePrompts(): Promise<SamplePromptDto[]> {
      return request<SamplePromptDto[]>('/ai/sample-prompts');
    },
  },

  orders: {
    place(req: PlaceOrderRequest): Promise<OrderDto> {
      return request<OrderDto>('/orders', {
        method: 'POST',
        body: JSON.stringify(req),
      });
    },
    getHistory(): Promise<OrderDto[]> {
      return request<OrderDto[]>('/orders');
    },
    getById(id: number): Promise<OrderDto> {
      return request<OrderDto>(`/orders/${id}`);
    },
  },

  admin: {
    getProducts(): Promise<ProductDto[]> {
      return request<ProductDto[]>('/admin/products');
    },
    updateInventory(productId: number, price: number, stockQuantity: number, isActive: boolean): Promise<ProductDto> {
      return request<ProductDto>(`/admin/products/${productId}/inventory`, {
        method: 'POST',
        body: JSON.stringify({ price, stockQuantity, isActive }),
      });
    },
    getSyncConfig(): Promise<InventorySyncConfigDto> {
      return request<InventorySyncConfigDto>('/admin/sync/config');
    },
    updateSyncConfig(config: InventorySyncConfigDto): Promise<void> {
      return request<void>('/admin/sync/config', {
        method: 'POST',
        body: JSON.stringify(config),
      });
    },
    testConnection(connectionString: string): Promise<{ success: boolean }> {
      return request<{ success: boolean }>('/admin/sync/test-connection', {
        method: 'POST',
        body: JSON.stringify({ connectionString }),
      });
    },
    runSync(): Promise<SyncResultDto> {
      return request<SyncResultDto>('/admin/sync/run', {
        method: 'POST',
      });
    },
  },
};
