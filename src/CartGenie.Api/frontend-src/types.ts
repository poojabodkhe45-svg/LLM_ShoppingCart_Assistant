// Shared types mirroring the backend DTOs (CartGenie.Application).
// Keeping these in one file makes it easy to spot drift if the API shape changes.

export interface ProductDto {
  id: number;
  name: string;
  description: string;
  category: string;
  brand: string;
  price: number;
  stockQuantity: number;
  imageUrl: string;
  features: string[];
  rating: number;
  reviewCount: number;
}

export interface ProductSearchResultDto {
  items: ProductDto[];
  totalCount: number;
  page: number;
  pageSize: number;
  availableCategories: string[];
  availableBrands: string[];
}

export interface CartItemDto {
  id: number;
  productId: number;
  name: string;
  imageUrl: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
  recommendationReason: string | null;
}

export interface CartDto {
  cartId: number;
  items: CartItemDto[];
  subtotal: number;
  estimatedTax: number;
  estimatedTotal: number;
  itemCount: number;
}

export interface RecommendedProductDto {
  productId: number;
  name: string;
  imageUrl: string;
  price: number;
  category: string;
  quantity: number;
  reason: string;
  confidenceScore: number;
}

export interface ChatHistoryItemDto {
  role: 'user' | 'assistant';
  content: string;
  createdAtUtc: string;
}

export interface ChatResponseDto {
  sessionId: string;
  assistantMessage: string;
  recommendations: RecommendedProductDto[];
  history: ChatHistoryItemDto[];
}

export interface SamplePromptDto {
  category: string;
  prompt: string;
}

export interface OrderItemDto {
  id: number;
  productId: number;
  productName: string;
  imageUrl: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
  recommendationReason: string | null;
}

export interface OrderDto {
  id: number;
  sessionId: string;
  customerName: string;
  email: string;
  shippingAddress: string;
  billingAddress: string;
  paymentMethod: string;
  subtotal: number;
  tax: number;
  total: number;
  createdAtUtc: string;
  status: string;
  items: OrderItemDto[];
}

export interface PlaceOrderRequest {
  customerName: string;
  email: string;
  shippingAddress: string;
  billingAddress: string;
  paymentMethod: string;
}

export interface InventorySyncConfigDto {
  connectionString: string;
  tableName: string;
  isSyncEnabled: boolean;
  colExternalId: string;
  colName: string;
  colDescription: string;
  colCategory: string;
  colBrand: string;
  colPrice: string;
  colStockQuantity: string;
  colImageUrl: string;
  colFeatures: string;
  colRating: string;
  colReviewCount: string;
  lastSyncUtc: string | null;
  lastSyncStatus: string | null;
}

export interface SyncResultDto {
  success: boolean;
  itemsSynced: number;
  itemsUpdated: number;
  itemsInserted: number;
  message: string;
}
