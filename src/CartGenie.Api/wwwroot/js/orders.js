import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { formatCurrency, escapeHtml, productImage } from './ui-utils.js';
bootstrapShell();
function orderCard(order, highlightId) {
    const isHighlighted = order.id === highlightId;
    const dateStr = new Date(order.createdAtUtc).toLocaleDateString(undefined, {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
    });
    return `
    <div class="order-card ${isHighlighted ? 'highlighted-order' : ''}" id="order-${order.id}">
      ${isHighlighted ? '<div class="order-highlight-badge">🪔 Just Placed</div>' : ''}
      <div class="order-card-header">
        <div class="order-meta-col">
          <span class="order-meta-label">ORDER PLACED</span>
          <span class="order-meta-value">${dateStr}</span>
        </div>
        <div class="order-meta-col">
          <span class="order-meta-label">TOTAL</span>
          <span class="order-meta-value">${formatCurrency(order.total)}</span>
        </div>
        <div class="order-meta-col">
          <span class="order-meta-label">SHIP TO</span>
          <span class="order-meta-value">${escapeHtml(order.customerName)}</span>
        </div>
        <div class="order-meta-col" style="margin-left: auto; text-align: right;">
          <span class="order-meta-label">ORDER #</span>
          <span class="order-meta-value">${order.id}</span>
        </div>
      </div>
      <div class="order-card-body">
        <div class="order-details-grid">
          <div class="order-items-list">
            ${order.items.map(item => `
              <div class="order-item-row">
                <div class="order-item-thumb">${productImage(item.imageUrl, item.productName)}</div>
                <div class="order-item-info">
                  <div class="order-item-name">${escapeHtml(item.productName)}</div>
                  <div class="order-item-price">${formatCurrency(item.unitPrice)} each &times; ${item.quantity}</div>
                  ${item.recommendationReason ? `
                    <div class="order-item-rec-reason">
                      <span class="rec-star">🪔</span> Recommended because: "${escapeHtml(item.recommendationReason)}"
                    </div>
                  ` : ''}
                </div>
                <div class="order-item-line-total">${formatCurrency(item.totalPrice)}</div>
              </div>
            `).join('')}
          </div>
          <div class="order-shipping-summary">
            <h4>Shipping Address</h4>
            <p>${escapeHtml(order.shippingAddress)}</p>
            <h4 style="margin-top: 14px;">Payment Method</h4>
            <p>${escapeHtml(order.paymentMethod)} (Mocked)</p>
            <h4 style="margin-top: 14px;">Status</h4>
            <span class="status-badge status-completed">${order.status}</span>
          </div>
        </div>
      </div>
    </div>
  `;
}
async function loadOrderHistory() {
    const container = document.getElementById('orders-container');
    if (!container)
        return;
    const urlParams = new URLSearchParams(window.location.search);
    const highlightId = urlParams.has('highlight') ? Number(urlParams.get('highlight')) : null;
    try {
        const orders = await api.orders.getHistory();
        if (orders.length === 0) {
            container.innerHTML = `
        <div class="empty-state">
          <h3>No orders found</h3>
          <p>You haven't placed any orders in this session yet.</p>
          <a class="btn btn-primary" href="/products.html" style="margin-top: 16px;">Go Shopping</a>
        </div>
      `;
            return;
        }
        container.innerHTML = orders.map(order => orderCard(order, highlightId)).join('');
        // Scroll to highlighted order if present
        if (highlightId) {
            const el = document.getElementById(`order-${highlightId}`);
            if (el) {
                el.scrollIntoView({ behavior: 'smooth', block: 'center' });
            }
        }
    }
    catch (err) {
        console.error('Failed to load order history:', err);
        container.innerHTML = `
      <div class="error-state">
        <p>Could not retrieve your order history. Please try refreshing the page.</p>
      </div>
    `;
    }
}
loadOrderHistory();
//# sourceMappingURL=orders.js.map