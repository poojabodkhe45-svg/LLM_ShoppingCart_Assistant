import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { formatCurrency, escapeHtml, showToast, refreshCartBadge, productImage } from './ui-utils.js';
bootstrapShell();
const form = document.getElementById('checkout-form');
const sameAsShipping = document.getElementById('sameAsShipping');
const billingAddressGroup = document.getElementById('billingAddressGroup');
const billingAddressInput = document.getElementById('billingAddress');
// Same as shipping address toggle
sameAsShipping.addEventListener('change', () => {
    if (sameAsShipping.checked) {
        billingAddressGroup.style.display = 'none';
        billingAddressInput.required = false;
    }
    else {
        billingAddressGroup.style.display = 'block';
        billingAddressInput.required = true;
    }
});
async function loadCheckoutSummary() {
    const itemsContainer = document.getElementById('checkout-summary-items');
    const totalsContainer = document.getElementById('checkout-summary-totals');
    if (!itemsContainer || !totalsContainer)
        return;
    try {
        const cart = await api.cart.get();
        if (cart.items.length === 0) {
            showToast('Your cart is empty. Redirecting to home...', 'info');
            setTimeout(() => {
                window.location.href = '/index.html';
            }, 2000);
            return;
        }
        // Render items summary
        itemsContainer.innerHTML = cart.items.map(item => `
      <div style="display: flex; gap: 12px; margin-bottom: 14px; align-items: center; border-bottom: 1px solid var(--line); padding-bottom: 10px;">
        <div style="width: 50px; height: 50px; flex-shrink: 0;">${productImage(item.imageUrl, item.name)}</div>
        <div style="flex: 1; font-size: 13px;">
          <div style="font-weight: 600;">${escapeHtml(item.name)}</div>
          <div style="color: var(--text-muted);">Qty: ${item.quantity} &times; ${formatCurrency(item.unitPrice)}</div>
        </div>
        <div style="font-weight: 600; font-size: 13px;">${formatCurrency(item.lineTotal)}</div>
      </div>
    `).join('');
        // Render totals
        totalsContainer.innerHTML = `
      <div class="summary-row"><span>Subtotal</span><span>${formatCurrency(cart.subtotal)}</span></div>
      <div class="summary-row"><span>Estimated tax</span><span>${formatCurrency(cart.estimatedTax)}</span></div>
      <div class="summary-row total"><span>Order total</span><span>${formatCurrency(cart.estimatedTotal)}</span></div>
    `;
    }
    catch (err) {
        console.error('Failed to load checkout details:', err);
        showToast('Failed to load checkout summary.', 'info');
    }
}
// Handle Form Submission
form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const fullName = document.getElementById('fullName').value;
    const email = document.getElementById('email').value;
    const shippingAddress = document.getElementById('shippingAddress').value;
    const billingAddress = sameAsShipping.checked ? shippingAddress : billingAddressInput.value;
    const paymentMethod = 'Credit Card'; // mock payment
    const submitBtn = form.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    submitBtn.textContent = 'Processing Order...';
    try {
        const order = await api.orders.place({
            customerName: fullName,
            email: email,
            shippingAddress: shippingAddress,
            billingAddress: billingAddress,
            paymentMethod: paymentMethod
        });
        showToast('Order placed successfully! Redirecting...', 'success');
        await refreshCartBadge();
        // Redirect to Order History page with placed order ID highlighted
        setTimeout(() => {
            window.location.href = `/orders.html?highlight=${order.id}`;
        }, 1500);
    }
    catch (err) {
        console.error('Failed to place order:', err);
        showToast('Failed to place order. Please try again.', 'info');
        submitBtn.disabled = false;
        submitBtn.textContent = 'Place Order';
    }
});
loadCheckoutSummary();
//# sourceMappingURL=checkout.js.map