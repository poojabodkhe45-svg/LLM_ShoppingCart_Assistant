import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { formatCurrency, renderStars, productImage, escapeHtml, showToast, refreshCartBadge } from './ui-utils.js';
bootstrapShell();
function getProductId() {
    const params = new URLSearchParams(window.location.search);
    const id = Number(params.get('id'));
    return Number.isFinite(id) && id > 0 ? id : null;
}
function relatedCard(p) {
    return `
    <a class="product-card" href="/product.html?id=${p.id}">
      <div class="product-card-media">${productImage(p.imageUrl, p.name)}</div>
      <div class="product-card-body">
        <div class="product-card-category">${escapeHtml(p.category)}</div>
        <div class="product-card-name">${escapeHtml(p.name)}</div>
        <div class="product-card-footer"><span class="price price-sm">${formatCurrency(p.price)}</span></div>
      </div>
    </a>
  `;
}
async function load() {
    const id = getProductId();
    const container = document.getElementById('pdp-root');
    if (!container)
        return;
    if (id === null) {
        container.innerHTML = `<div class="empty-state"><h3>Product not found</h3><p>No product id was given.</p></div>`;
        return;
    }
    try {
        const product = await api.products.getById(id);
        renderProduct(product);
        const related = await api.products.getRelated(id);
        const relatedGrid = document.getElementById('related-grid');
        if (relatedGrid) {
            relatedGrid.innerHTML = related.length
                ? related.map(relatedCard).join('')
                : `<p style="color: var(--text-muted)">No related products found.</p>`;
        }
    }
    catch (err) {
        container.innerHTML = `<div class="empty-state"><h3>Product not found</h3><p>It may have been removed from the catalog.</p></div>`;
        console.error(err);
    }
}
function renderProduct(p) {
    document.title = `${p.name} — Cart Genie`;
    const mediaEl = document.getElementById('pdp-media');
    if (mediaEl)
        mediaEl.innerHTML = productImage(p.imageUrl, p.name);
    setText('pdp-category', p.category);
    setText('pdp-title', p.name);
    setText('pdp-brand', `by ${p.brand}`);
    setText('pdp-price', formatCurrency(p.price));
    setText('pdp-desc', p.description);
    const ratingEl = document.getElementById('pdp-rating');
    if (ratingEl)
        ratingEl.innerHTML = `<span class="star-rating">${renderStars(p.rating)}</span> ${p.rating.toFixed(1)} (${p.reviewCount} reviews)`;
    const stockEl = document.getElementById('pdp-stock');
    if (stockEl) {
        const inStock = p.stockQuantity > 0;
        stockEl.textContent = inStock ? `In stock (${p.stockQuantity} available)` : 'Out of stock';
        stockEl.classList.toggle('out', !inStock);
    }
    const featuresEl = document.getElementById('pdp-features');
    if (featuresEl) {
        featuresEl.innerHTML = p.features.map((f) => `<li>${escapeHtml(f)}</li>`).join('');
    }
    const qtyInput = document.getElementById('pdp-qty-input');
    const addBtn = document.getElementById('pdp-add-btn');
    document.getElementById('pdp-qty-minus')?.addEventListener('click', () => {
        if (qtyInput && Number(qtyInput.value) > 1)
            qtyInput.value = String(Number(qtyInput.value) - 1);
    });
    document.getElementById('pdp-qty-plus')?.addEventListener('click', () => {
        if (qtyInput)
            qtyInput.value = String(Number(qtyInput.value) + 1);
    });
    addBtn?.addEventListener('click', async () => {
        const qty = Math.max(1, Number(qtyInput?.value ?? 1));
        addBtn.disabled = true;
        try {
            await api.cart.add(p.id, qty);
            showToast(`Added ${qty} × ${p.name} to your cart.`);
            await refreshCartBadge();
        }
        catch (err) {
            showToast('Could not add to cart. Please try again.', 'info');
            console.error(err);
        }
        finally {
            addBtn.disabled = false;
        }
    });
    if (p.stockQuantity <= 0 && addBtn)
        addBtn.disabled = true;
}
function setText(id, text) {
    const el = document.getElementById(id);
    if (el)
        el.textContent = text;
}
load();
//# sourceMappingURL=pdp.js.map