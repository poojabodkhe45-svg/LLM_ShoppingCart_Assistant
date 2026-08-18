import { api } from './api-client.js';

export function formatCurrency(amount: number): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(amount);
}

export function escapeHtml(value: string): string {
  const div = document.createElement('div');
  div.textContent = value;
  return div.innerHTML;
}

export function renderStars(rating: number): string {
  const full = Math.round(rating);
  return '★'.repeat(full) + '☆'.repeat(5 - full);
}

let toastContainer: HTMLDivElement | null = null;

export function showToast(message: string, kind: 'success' | 'info' = 'success'): void {
  if (!toastContainer) {
    toastContainer = document.createElement('div');
    toastContainer.className = 'toast-stack';
    document.body.appendChild(toastContainer);
  }

  const toast = document.createElement('div');
  toast.className = `toast ${kind}`;
  toast.textContent = message;
  toastContainer.appendChild(toast);

  setTimeout(() => {
    toast.style.opacity = '0';
    toast.style.transition = 'opacity 0.2s ease';
    setTimeout(() => toast.remove(), 200);
  }, 2600);
}

/** Refreshes the item-count badge in the top nav. Call after any cart mutation. */
export async function refreshCartBadge(): Promise<void> {
  const badge = document.querySelector<HTMLElement>('[data-cart-badge]');
  if (!badge) return;

  try {
    const cart = await api.cart.get();
    badge.textContent = String(cart.itemCount);
    badge.style.display = cart.itemCount > 0 ? 'inline-block' : 'none';
  } catch {
    // Non-fatal - leave the badge as-is if the cart endpoint is unreachable.
  }
}

export function productImage(url: string, alt: string, className = ''): string {
  const safeUrl = url || '/images/products/placeholder.svg';
  return `<img src="${escapeHtml(safeUrl)}" alt="${escapeHtml(alt)}" class="${className}" loading="lazy" onerror="this.src='/images/products/placeholder.svg'" />`;
}
