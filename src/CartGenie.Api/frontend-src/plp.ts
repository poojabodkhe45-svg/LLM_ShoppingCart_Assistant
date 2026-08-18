import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { formatCurrency, renderStars, productImage, escapeHtml } from './ui-utils.js';
import type { ProductDto, ProductSearchResultDto } from './types.js';

bootstrapShell();

const PAGE_SIZE = 12;

interface FilterState {
  search: string;
  category: string;
  brand: string;
  minPrice: string;
  maxPrice: string;
  sortBy: string;
  page: number;
}

function readStateFromUrl(): FilterState {
  const params = new URLSearchParams(window.location.search);
  return {
    search: params.get('search') ?? '',
    category: params.get('category') ?? '',
    brand: params.get('brand') ?? '',
    minPrice: params.get('minPrice') ?? '',
    maxPrice: params.get('maxPrice') ?? '',
    sortBy: params.get('sortBy') ?? 'relevance',
    page: Number(params.get('page') ?? '1'),
  };
}

function writeStateToUrl(state: FilterState): void {
  const params = new URLSearchParams();
  if (state.search) params.set('search', state.search);
  if (state.category) params.set('category', state.category);
  if (state.brand) params.set('brand', state.brand);
  if (state.minPrice) params.set('minPrice', state.minPrice);
  if (state.maxPrice) params.set('maxPrice', state.maxPrice);
  if (state.sortBy !== 'relevance') params.set('sortBy', state.sortBy);
  if (state.page > 1) params.set('page', String(state.page));
  history.replaceState(null, '', `/products.html?${params.toString()}`);
}

let state = readStateFromUrl();

function productCard(p: ProductDto): string {
  return `
    <a class="product-card" href="/product.html?id=${p.id}">
      <div class="product-card-media">${productImage(p.imageUrl, p.name)}</div>
      <div class="product-card-body">
        <div class="product-card-category">${escapeHtml(p.category)}</div>
        <div class="product-card-name">${escapeHtml(p.name)}</div>
        <div class="product-card-meta"><span class="star-rating">${renderStars(p.rating)}</span> (${p.reviewCount})</div>
        <div class="product-card-footer">
          <span class="price price-sm">${formatCurrency(p.price)}</span>
          <span style="font-size:12px; color: var(--text-muted)">${p.stockQuantity > 0 ? 'In stock' : 'Out of stock'}</span>
        </div>
      </div>
    </a>
  `;
}

function renderFilterPanel(result: ProductSearchResultDto): void {
  const panel = document.getElementById('filter-panel');
  if (!panel) return;

  panel.innerHTML = `
    <div class="filter-group">
      <div class="filter-group-title">Category</div>
      <label class="filter-option"><input type="radio" name="category" value="" ${!state.category ? 'checked' : ''} /> All categories</label>
      ${result.availableCategories
        .map((c) => `<label class="filter-option"><input type="radio" name="category" value="${escapeHtml(c)}" ${state.category === c ? 'checked' : ''} /> ${escapeHtml(c)}</label>`)
        .join('')}
    </div>
    <div class="filter-group">
      <div class="filter-group-title">Brand</div>
      <label class="filter-option"><input type="radio" name="brand" value="" ${!state.brand ? 'checked' : ''} /> All brands</label>
      ${result.availableBrands
        .map((b) => `<label class="filter-option"><input type="radio" name="brand" value="${escapeHtml(b)}" ${state.brand === b ? 'checked' : ''} /> ${escapeHtml(b)}</label>`)
        .join('')}
    </div>
    <div class="filter-group">
      <div class="filter-group-title">Price range</div>
      <div class="price-range-row">
        <input type="number" placeholder="Min" id="min-price-input" value="${escapeHtml(state.minPrice)}" min="0" />
        <span>–</span>
        <input type="number" placeholder="Max" id="max-price-input" value="${escapeHtml(state.maxPrice)}" min="0" />
      </div>
      <button class="btn btn-outline btn-sm btn-block" style="margin-top:10px" id="apply-price-btn">Apply</button>
    </div>
    <button class="btn btn-ghost btn-sm btn-block" id="clear-filters-btn">Clear all filters</button>
  `;

  panel.querySelectorAll<HTMLInputElement>('input[name="category"]').forEach((el) =>
    el.addEventListener('change', () => { state.category = el.value; state.page = 1; loadProducts(); })
  );
  panel.querySelectorAll<HTMLInputElement>('input[name="brand"]').forEach((el) =>
    el.addEventListener('change', () => { state.brand = el.value; state.page = 1; loadProducts(); })
  );
  panel.querySelector('#apply-price-btn')?.addEventListener('click', () => {
    state.minPrice = (document.getElementById('min-price-input') as HTMLInputElement).value;
    state.maxPrice = (document.getElementById('max-price-input') as HTMLInputElement).value;
    state.page = 1;
    loadProducts();
  });
  panel.querySelector('#clear-filters-btn')?.addEventListener('click', () => {
    state = { search: state.search, category: '', brand: '', minPrice: '', maxPrice: '', sortBy: 'relevance', page: 1 };
    loadProducts();
  });
}

function renderPagination(result: ProductSearchResultDto): void {
  const container = document.getElementById('pagination');
  if (!container) return;

  const totalPages = Math.max(1, Math.ceil(result.totalCount / result.pageSize));
  if (totalPages <= 1) {
    container.innerHTML = '';
    return;
  }

  const buttons: string[] = [];
  for (let i = 1; i <= totalPages; i++) {
    if (i === 1 || i === totalPages || Math.abs(i - state.page) <= 1) {
      buttons.push(`<button data-page="${i}" class="${i === state.page ? 'active' : ''}">${i}</button>`);
    } else if (buttons[buttons.length - 1] !== '<span style="padding:0 4px">…</span>') {
      buttons.push('<span style="padding:0 4px">…</span>');
    }
  }

  container.innerHTML = buttons.join('');
  container.querySelectorAll<HTMLButtonElement>('button[data-page]').forEach((btn) =>
    btn.addEventListener('click', () => {
      state.page = Number(btn.dataset.page);
      loadProducts();
      window.scrollTo({ top: 0, behavior: 'smooth' });
    })
  );
}

async function loadProducts(): Promise<void> {
  writeStateToUrl(state);

  const grid = document.getElementById('plp-grid');
  const resultCount = document.getElementById('result-count');
  const sortSelect = document.getElementById('sort-select') as HTMLSelectElement | null;
  if (!grid) return;

  grid.innerHTML = Array.from({ length: 8 }).map(() => `<div class="skel skel-card"></div>`).join('');
  if (sortSelect) sortSelect.value = state.sortBy;

  try {
    const result = await api.products.search({
      search: state.search || undefined,
      category: state.category || undefined,
      brand: state.brand || undefined,
      minPrice: state.minPrice || undefined,
      maxPrice: state.maxPrice || undefined,
      sortBy: state.sortBy,
      page: state.page,
      pageSize: PAGE_SIZE,
    });

    grid.innerHTML = result.items.length
      ? result.items.map(productCard).join('')
      : `<div class="empty-state" style="grid-column: 1 / -1;"><h3>No products found</h3><p>Try adjusting your filters or search term.</p></div>`;

    if (resultCount) {
      resultCount.textContent = `${result.totalCount} result${result.totalCount === 1 ? '' : 's'}`;
    }

    renderFilterPanel(result);
    renderPagination(result);
  } catch (err) {
    grid.innerHTML = `<p style="color: var(--text-muted)">Couldn't load products right now.</p>`;
    console.error(err);
  }
}

document.getElementById('sort-select')?.addEventListener('change', (e) => {
  state.sortBy = (e.target as HTMLSelectElement).value;
  state.page = 1;
  loadProducts();
});

const searchInput = document.getElementById('plp-search-input') as HTMLInputElement | null;
if (searchInput) {
  searchInput.value = state.search;
  searchInput.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') {
      state.search = searchInput.value.trim();
      state.page = 1;
      loadProducts();
    }
  });
}

loadProducts();
