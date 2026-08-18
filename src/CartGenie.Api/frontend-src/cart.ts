import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { formatCurrency, productImage, escapeHtml, showToast, refreshCartBadge } from './ui-utils.js';
import type { CartDto, CartItemDto } from './types.js';

bootstrapShell();

function itemRow(item: CartItemDto): string {
  return `
    <div class="cart-item-row" data-cart-row data-product-id="${item.productId}">
      <div class="cart-item-thumb">${productImage(item.imageUrl, item.name)}</div>
      <div>
        <div class="cart-item-name">${escapeHtml(item.name)}</div>
        <div style="font-size:13px; color: var(--text-muted)">${formatCurrency(item.unitPrice)} each</div>
        ${item.recommendationReason ? `<div class="cart-item-reason">🪔 ${escapeHtml(item.recommendationReason)}</div>` : ''}
        <a class="remove-link" data-remove-btn href="javascript:void(0)">Remove</a>
      </div>
      <div class="qty-stepper">
        <button data-qty-minus aria-label="Decrease quantity">−</button>
        <input type="text" value="${item.quantity}" data-qty-input readonly />
        <button data-qty-plus aria-label="Increase quantity">+</button>
      </div>
      <div class="price" style="min-width:90px; text-align:right;">${formatCurrency(item.lineTotal)}</div>
    </div>
  `;
}

function renderCart(cart: CartDto): void {
  const itemsContainer = document.getElementById('cart-items');
  const summaryContainer = document.getElementById('cart-summary');
  if (!itemsContainer || !summaryContainer) return;

  if (cart.items.length === 0) {
    itemsContainer.innerHTML = `
      <div class="empty-state">
        <h3>Your cart is empty</h3>
        <p>Browse the catalog, or ask the AI assistant to build a shopping list for you.</p>
        <a class="btn btn-primary" href="/products.html" style="margin-top: 16px;">Browse products</a>
      </div>
    `;
    summaryContainer.innerHTML = '';
    return;
  }

  itemsContainer.innerHTML = cart.items.map(itemRow).join('');

  summaryContainer.innerHTML = `
    <h3 style="font-size:17px; margin-bottom: 14px;">Order summary</h3>
    <div class="summary-row"><span>Subtotal (${cart.itemCount} items)</span><span>${formatCurrency(cart.subtotal)}</span></div>
    <div class="summary-row"><span>Estimated tax</span><span>${formatCurrency(cart.estimatedTax)}</span></div>
    <div class="summary-row total"><span>Estimated total</span><span>${formatCurrency(cart.estimatedTotal)}</span></div>
    <button class="btn btn-dark btn-block" style="margin-top:16px" id="checkout-btn">Proceed to checkout</button>
    <p style="font-size:12px; color: var(--text-muted); margin-top:10px; text-align:center;">
      Checkout isn't wired up in this build yet — this is where shipping, billing, and payment would go next.
    </p>
  `;

  document.getElementById('checkout-btn')?.addEventListener('click', () => {
    window.location.href = '/checkout.html';
  });

  itemsContainer.querySelectorAll<HTMLElement>('[data-cart-row]').forEach((row) => {
    const productId = Number(row.dataset.productId);
    const qtyInput = row.querySelector<HTMLInputElement>('[data-qty-input]')!;

    row.querySelector('[data-qty-minus]')?.addEventListener('click', () =>
      updateQuantity(productId, Math.max(0, Number(qtyInput.value) - 1))
    );
    row.querySelector('[data-qty-plus]')?.addEventListener('click', () =>
      updateQuantity(productId, Number(qtyInput.value) + 1)
    );
    row.querySelector('[data-remove-btn]')?.addEventListener('click', () => removeItem(productId));
  });
}

async function load(): Promise<void> {
  const itemsContainer = document.getElementById('cart-items');
  if (itemsContainer) itemsContainer.innerHTML = `<div class="skel" style="height:300px"></div>`;

  try {
    const cart = await api.cart.get();
    renderCart(cart);
  } catch (err) {
    console.error(err);
  }
}

async function updateQuantity(productId: number, quantity: number): Promise<void> {
  try {
    const cart = await api.cart.update(productId, quantity);
    renderCart(cart);
    await refreshCartBadge();
  } catch (err) {
    showToast('Could not update quantity.', 'info');
    console.error(err);
  }
}

async function removeItem(productId: number): Promise<void> {
  try {
    const cart = await api.cart.remove(productId);
    renderCart(cart);
    await refreshCartBadge();
    showToast('Item removed from cart.');
  } catch (err) {
    showToast('Could not remove item.', 'info');
    console.error(err);
  }
}

load();
