import { bootstrapShell } from './shell.js';
import { api } from './api-client.js';
import { escapeHtml, showToast, productImage } from './ui-utils.js';
bootstrapShell();
// Elements
const tabBtns = document.querySelectorAll('.tab-btn');
const tabContents = document.querySelectorAll('.tab-content');
const inventoryTbody = document.getElementById('inventory-tbody');
const inventorySearch = document.getElementById('inventory-search');
let allProducts = [];
// Tab switching
tabBtns.forEach(btn => {
    btn.addEventListener('click', () => {
        const tabName = btn.getAttribute('data-tab');
        tabBtns.forEach(b => b.classList.remove('active'));
        tabContents.forEach(c => c.classList.remove('active'));
        btn.classList.add('active');
        document.getElementById(`tab-${tabName}`)?.classList.add('active');
    });
});
// --- INVENTORY MANAGEMENT ---
async function loadInventory() {
    if (!inventoryTbody)
        return;
    inventoryTbody.innerHTML = `<tr><td colspan="8" style="text-align: center; padding: 40px; color: var(--text-muted);">Loading catalog...</td></tr>`;
    try {
        allProducts = await api.admin.getProducts();
        renderInventoryList(allProducts);
    }
    catch (err) {
        console.error('Failed to load products:', err);
        inventoryTbody.innerHTML = `<tr><td colspan="8" style="text-align: center; padding: 40px; color: var(--red);">Failed to load product catalog.</td></tr>`;
    }
}
function renderInventoryList(products) {
    if (!inventoryTbody)
        return;
    if (products.length === 0) {
        inventoryTbody.innerHTML = `<tr><td colspan="8" style="text-align: center; padding: 40px; color: var(--text-muted);">No products found.</td></tr>`;
        return;
    }
    inventoryTbody.innerHTML = products.map(product => `
    <tr data-product-row data-id="${product.id}">
      <td>
        <div style="width: 40px; height: 40px;">
          ${productImage(product.imageUrl, product.name)}
        </div>
      </td>
      <td>
        <div style="font-weight: 600; font-size: 14px;">${escapeHtml(product.name)}</div>
        <div style="font-size: 12px; color: var(--text-muted);">${escapeHtml(product.brand)}</div>
      </td>
      <td style="font-size: 13px;">${escapeHtml(product.category)}</td>
      <td style="font-size: 13px;">${escapeHtml(product.brand)}</td>
      <td>
        <input type="number" class="admin-input price-input" value="${product.price}" step="0.01" min="0" style="width: 90px;" />
      </td>
      <td>
        <input type="number" class="admin-input stock-input" value="${product.stockQuantity}" min="0" style="width: 70px;" />
      </td>
      <td style="text-align: center;">
        <input type="checkbox" class="active-checkbox" ${product.stockQuantity > 0 ? 'checked' : ''} />
      </td>
      <td style="text-align: center;">
        <button class="btn btn-dark btn-sm save-row-btn">Save</button>
      </td>
    </tr>
  `).join('');
    // Wire Row Save Events
    inventoryTbody.querySelectorAll('[data-product-row]').forEach(row => {
        const productId = Number(row.dataset.id);
        const priceInput = row.querySelector('.price-input');
        const stockInput = row.querySelector('.stock-input');
        const activeCheckbox = row.querySelector('.active-checkbox');
        const saveBtn = row.querySelector('.save-row-btn');
        saveBtn.addEventListener('click', async () => {
            saveBtn.disabled = true;
            saveBtn.textContent = '...';
            const price = Number(priceInput.value);
            const stock = Number(stockInput.value);
            const isActive = activeCheckbox.checked;
            try {
                await api.admin.updateInventory(productId, price, stock, isActive);
                showToast('Inventory updated successfully!', 'success');
            }
            catch (err) {
                console.error('Update inventory failed:', err);
                showToast('Failed to update inventory.', 'info');
            }
            finally {
                saveBtn.disabled = false;
                saveBtn.textContent = 'Save';
            }
        });
    });
}
// Client-side search filtering
inventorySearch.addEventListener('input', () => {
    const query = inventorySearch.value.toLowerCase().trim();
    const filtered = allProducts.filter(p => p.name.toLowerCase().includes(query) ||
        p.category.toLowerCase().includes(query) ||
        p.brand.toLowerCase().includes(query));
    renderInventoryList(filtered);
});
// --- SQL SYNC SETTINGS ---
const syncForm = document.getElementById('sync-config-form');
const testConnectionBtn = document.getElementById('test-connection-btn');
const runSyncBtn = document.getElementById('run-sync-btn');
const consoleLogs = document.getElementById('console-logs');
const syncLastStatus = document.getElementById('sync-last-status');
const syncLastTime = document.getElementById('sync-last-time');
function logToConsole(message) {
    if (!consoleLogs)
        return;
    const timestamp = new Date().toLocaleTimeString();
    consoleLogs.textContent = `[${timestamp}] ${message}\n` + consoleLogs.textContent;
}
async function loadSyncConfig() {
    try {
        const config = await api.admin.getSyncConfig();
        document.getElementById('connectionString').value = config.connectionString;
        document.getElementById('tableName').value = config.tableName;
        document.getElementById('colExternalId').value = config.colExternalId;
        document.getElementById('colName').value = config.colName;
        document.getElementById('colDescription').value = config.colDescription;
        document.getElementById('colCategory').value = config.colCategory;
        document.getElementById('colBrand').value = config.colBrand;
        document.getElementById('colPrice').value = config.colPrice;
        document.getElementById('colStockQuantity').value = config.colStockQuantity;
        document.getElementById('colImageUrl').value = config.colImageUrl;
        document.getElementById('colFeatures').value = config.colFeatures;
        document.getElementById('colRating').value = config.colRating;
        document.getElementById('colReviewCount').value = config.colReviewCount;
        if (config.lastSyncStatus) {
            syncLastStatus.textContent = config.lastSyncStatus;
            syncLastStatus.className = config.lastSyncStatus.includes('Error') ? 'status-value text-red' : 'status-value text-teal';
        }
        if (config.lastSyncUtc) {
            syncLastTime.textContent = new Date(config.lastSyncUtc).toLocaleString();
        }
    }
    catch (err) {
        console.error('Failed to load sync configuration:', err);
        logToConsole('Error: Failed to load connection configuration.');
    }
}
// Test Connection
testConnectionBtn.addEventListener('click', async () => {
    const connectionString = document.getElementById('connectionString').value;
    if (!connectionString.trim()) {
        showToast('Please enter a connection string first.', 'info');
        return;
    }
    testConnectionBtn.disabled = true;
    testConnectionBtn.textContent = 'Testing...';
    logToConsole('Testing database connection...');
    try {
        const result = await api.admin.testConnection(connectionString);
        if (result.success) {
            logToConsole('Connection successful! Database is reachable.');
            showToast('Connection test passed!', 'success');
        }
        else {
            logToConsole('Connection failed! Check credentials, server path, or network rules.');
            showToast('Connection test failed.', 'info');
        }
    }
    catch (err) {
        console.error(err);
        logToConsole(`Error: ${err}`);
        showToast('Connection test error occurred.', 'info');
    }
    finally {
        testConnectionBtn.disabled = false;
        testConnectionBtn.textContent = 'Test Connection';
    }
});
// Save configuration
syncForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const config = {
        connectionString: document.getElementById('connectionString').value,
        tableName: document.getElementById('tableName').value,
        isSyncEnabled: true,
        colExternalId: document.getElementById('colExternalId').value,
        colName: document.getElementById('colName').value,
        colDescription: document.getElementById('colDescription').value,
        colCategory: document.getElementById('colCategory').value,
        colBrand: document.getElementById('colBrand').value,
        colPrice: document.getElementById('colPrice').value,
        colStockQuantity: document.getElementById('colStockQuantity').value,
        colImageUrl: document.getElementById('colImageUrl').value,
        colFeatures: document.getElementById('colFeatures').value,
        colRating: document.getElementById('colRating').value,
        colReviewCount: document.getElementById('colReviewCount').value,
        lastSyncUtc: null,
        lastSyncStatus: null
    };
    const saveBtn = syncForm.querySelector('button[type="submit"]');
    saveBtn.disabled = true;
    logToConsole('Saving SQL synchronization settings...');
    try {
        await api.admin.updateSyncConfig(config);
        logToConsole('Configuration saved successfully.');
        showToast('Configuration saved!', 'success');
    }
    catch (err) {
        console.error(err);
        logToConsole('Error: Failed to save sync configuration.');
        showToast('Failed to save configuration.', 'info');
    }
    finally {
        saveBtn.disabled = false;
    }
});
// Run Sync Action
runSyncBtn.addEventListener('click', async () => {
    runSyncBtn.disabled = true;
    runSyncBtn.textContent = '🪔 Synchronizing...';
    logToConsole('Initializing external database catalog sync...');
    logToConsole('Querying external rows, resolving diffs, generating embeddings...');
    try {
        const result = await api.admin.runSync();
        if (result.success) {
            logToConsole(`Sync Complete! ${result.message}`);
            showToast('Catalog sync complete!', 'success');
            syncLastStatus.textContent = result.message;
            syncLastStatus.className = 'status-value text-teal';
            syncLastTime.textContent = new Date().toLocaleString();
            // Refresh inventory list
            await loadInventory();
        }
        else {
            logToConsole(`Sync failed: ${result.message}`);
            showToast('Catalog sync failed.', 'info');
            syncLastStatus.textContent = `Failed: ${result.message}`;
            syncLastStatus.className = 'status-value text-red';
        }
    }
    catch (err) {
        console.error(err);
        logToConsole(`Sync error: ${err}`);
        showToast('Sync error occurred.', 'info');
    }
    finally {
        runSyncBtn.disabled = false;
        runSyncBtn.textContent = 'Run Catalog Synchronization Now';
    }
});
loadInventory();
loadSyncConfig();
//# sourceMappingURL=admin.js.map