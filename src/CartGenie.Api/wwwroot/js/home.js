import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { formatCurrency, renderStars, productImage, escapeHtml } from './ui-utils.js';
const widget = bootstrapShell();
document.querySelectorAll('[data-hero-prompt]').forEach((btn) => {
    btn.addEventListener('click', () => widget.openWithPrompt(btn.dataset.heroPrompt ?? ''));
});
function productCard(p) {
    return `
    <a class="product-card" href="/product.html?id=${p.id}">
      <div class="product-card-media">${productImage(p.imageUrl, p.name)}</div>
      <div class="product-card-body">
        <div class="product-card-category">${escapeHtml(p.category)}</div>
        <div class="product-card-name">${escapeHtml(p.name)}</div>
        <div class="product-card-meta"><span class="star-rating">${renderStars(p.rating)}</span> (${p.reviewCount})</div>
        <div class="product-card-footer">
          <span class="price price-sm">${formatCurrency(p.price)}</span>
        </div>
      </div>
    </a>
  `;
}
function skeletonGrid(count) {
    return Array.from({ length: count }).map(() => `<div class="skel skel-card"></div>`).join('');
}
async function loadFeatured() {
    const grid = document.getElementById('featured-grid');
    const trendingGrid = document.getElementById('trending-grid');
    const categoryRow = document.getElementById('category-row');
    if (!grid || !trendingGrid)
        return;
    grid.innerHTML = skeletonGrid(8);
    trendingGrid.innerHTML = skeletonGrid(4);
    try {
        const [featured, trending] = await Promise.all([
            api.products.search({ sortBy: 'rating', pageSize: 8 }),
            api.products.search({ sortBy: 'newest', pageSize: 4 }),
        ]);
        grid.innerHTML = featured.items.map(productCard).join('');
        trendingGrid.innerHTML = trending.items.map(productCard).join('');
        if (categoryRow) {
            categoryRow.innerHTML = featured.availableCategories
                .map((c) => `<a class="category-pill" href="/products.html?category=${encodeURIComponent(c)}">${escapeHtml(c)}</a>`)
                .join('');
        }
    }
    catch (err) {
        grid.innerHTML = `<p style="color: var(--text-muted)">Couldn't load products right now.</p>`;
        console.error(err);
    }
}
loadFeatured();
//# sourceMappingURL=home.js.map