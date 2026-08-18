import { api } from './api-client.js';
import { formatCurrency, escapeHtml, showToast, refreshCartBadge, productImage } from './ui-utils.js';
import type { RecommendedProductDto, ChatHistoryItemDto } from './types.js';

interface EditableRecommendation extends RecommendedProductDto {
  removed: boolean;
}

/**
 * Self-contained floating AI shopping assistant widget. Mounts itself into
 * any page that includes this script and a `<div id="ai-widget-root">`
 * placeholder (see partials in each .html page). Owns its own state for the
 * current recommendation list so the shopper can edit quantities / remove
 * items before bulk-adding to the cart - the backend's conversation memory
 * (per session id) means a follow-up message like "replace the TV with a
 * projector" still resolves correctly even though editing here is client-side.
 */
export class AiAssistantWidget {
  private root: HTMLElement;
  private isOpen = false;
  private isSending = false;
  private currentRecommendations: EditableRecommendation[] = [];
  private history: ChatHistoryItemDto[] = [];
  private turns: Array<{ type: 'user'; text: string } | { type: 'assistant'; text: string; recs?: EditableRecommendation[] }> = [];

  constructor(rootId: string) {
    const root = document.getElementById(rootId);
    if (!root) throw new Error(`AiAssistantWidget: missing #${rootId} mount point`);
    this.root = root;
    this.render();
    this.loadSamplePrompts();
    this.restoreSessionState();
  }

  private render(): void {
    this.root.innerHTML = `
      <button class="ai-launcher" data-ai-launcher aria-label="Open AI shopping assistant"></button>
      <div class="ai-panel hidden" data-ai-panel>
        <div class="ai-panel-header">
          <div class="ai-panel-title"><span>🪔</span> Cart Genie Assistant</div>
          <button class="ai-panel-close" data-ai-close aria-label="Close">&times;</button>
        </div>
        <div class="ai-panel-body" data-ai-body>
          <div class="ai-msg assistant">
            <div class="ai-msg-bubble">
              Hi! Tell me what you're setting up — like "setup a new office conference room" —
              and I'll put together a complete shopping list with reasons for each item.
            </div>
          </div>
          <div class="ai-suggestions" data-ai-suggestions></div>
        </div>
        <div class="ai-panel-input-row">
          <input type="text" placeholder="e.g. Build a high-end gaming setup" data-ai-input aria-label="Message the AI assistant" />
          <button class="ai-send-btn" data-ai-send aria-label="Send">➤</button>
        </div>
      </div>
    `;

    this.root.querySelector('[data-ai-launcher]')!.addEventListener('click', () => this.open());
    this.root.querySelector('[data-ai-close]')!.addEventListener('click', () => this.close());

    const input = this.root.querySelector<HTMLInputElement>('[data-ai-input]')!;
    const sendBtn = this.root.querySelector<HTMLButtonElement>('[data-ai-send]')!;

    sendBtn.addEventListener('click', () => this.sendMessage(input.value));
    input.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') this.sendMessage(input.value);
    });
  }

  private async loadSamplePrompts(): Promise<void> {
    try {
      const prompts = await api.ai.getSamplePrompts();
      const container = this.root.querySelector('[data-ai-suggestions]');
      if (!container) return;

      const shown = prompts.slice(0, 5);
      container.innerHTML = shown
        .map((p) => `<button class="ai-suggestion-chip" data-prompt="${escapeHtml(p.prompt)}">${escapeHtml(p.prompt)}</button>`)
        .join('');

      container.querySelectorAll<HTMLButtonElement>('[data-prompt]').forEach((chip) => {
        chip.addEventListener('click', () => this.sendMessage(chip.dataset.prompt ?? ''));
      });
    } catch {
      // Sample prompts are a nice-to-have; fail silently if unreachable.
    }
  }

  open(): void {
    this.isOpen = true;
    this.root.querySelector('[data-ai-panel]')!.classList.remove('hidden');
    this.root.querySelector('[data-ai-launcher]')!.classList.add('hidden');
    this.root.querySelector<HTMLInputElement>('[data-ai-input]')?.focus();
    this.saveSessionState();
  }

  close(): void {
    this.isOpen = false;
    this.root.querySelector('[data-ai-panel]')!.classList.add('hidden');
    this.root.querySelector('[data-ai-launcher]')!.classList.remove('hidden');
    this.saveSessionState();
  }

  /** Opens the widget and immediately sends a prompt - used by "Ask the AI assistant" entry points elsewhere on the site. */
  async openWithPrompt(message: string): Promise<void> {
    this.open();
    await this.sendMessage(message);
  }

  private async sendMessage(rawMessage: string): Promise<void> {
    const message = rawMessage.trim();
    if (!message || this.isSending) return;

    const input = this.root.querySelector<HTMLInputElement>('[data-ai-input]')!;
    input.value = '';

    const suggestionsContainer = this.root.querySelector('[data-ai-suggestions]');
    if (suggestionsContainer) {
      suggestionsContainer.innerHTML = '';
    }

    this.appendUserMessage(message);
    this.appendTypingIndicator();
    this.isSending = true;
    this.setSendEnabled(false);

    this.turns.push({ type: 'user', text: message });
    this.saveSessionState();

    try {
      const response = await api.ai.chat(message);
      this.removeTypingIndicator();
      this.appendAssistantMessage(response.assistantMessage);

      const localRecommendations = response.recommendations.map((r) => ({ ...r, removed: false }));
      this.history = response.history;

      this.turns.push({ type: 'assistant', text: response.assistantMessage, recs: localRecommendations });
      this.saveSessionState();

      this.renderRecommendations(localRecommendations);
    } catch (err) {
      this.removeTypingIndicator();
      const errMsg = "Sorry, I ran into a problem reaching the assistant. Please try again in a moment.";
      this.appendAssistantMessage(errMsg);
      this.turns.push({ type: 'assistant', text: errMsg });
      this.saveSessionState();
      console.error(err);
    } finally {
      this.isSending = false;
      this.setSendEnabled(true);
    }
  }

  private setSendEnabled(enabled: boolean): void {
    this.root.querySelector<HTMLButtonElement>('[data-ai-send]')!.disabled = !enabled;
  }

  private getBody(): HTMLElement {
    return this.root.querySelector('[data-ai-body]')!;
  }

  private scrollToBottom(): void {
    const body = this.getBody();
    body.scrollTop = body.scrollHeight;
  }

  private appendUserMessage(text: string): void {
    const body = this.getBody();
    const el = document.createElement('div');
    el.className = 'ai-msg user';
    el.innerHTML = `<div class="ai-msg-bubble">${escapeHtml(text)}</div>`;
    body.appendChild(el);
    this.scrollToBottom();
  }

  private appendAssistantMessage(text: string): void {
    const body = this.getBody();
    const el = document.createElement('div');
    el.className = 'ai-msg assistant';
    el.innerHTML = `<div class="ai-msg-bubble">${escapeHtml(text)}</div>`;
    body.appendChild(el);
    this.scrollToBottom();
  }

  private appendTypingIndicator(): void {
    const body = this.getBody();
    const el = document.createElement('div');
    el.className = 'ai-msg assistant';
    el.setAttribute('data-typing-indicator', '');
    el.innerHTML = `<div class="ai-typing"><span></span><span></span><span></span></div>`;
    body.appendChild(el);
    this.scrollToBottom();
  }

  private removeTypingIndicator(): void {
    this.getBody().querySelector('[data-typing-indicator]')?.remove();
  }

  private renderRecommendations(recs: EditableRecommendation[]): void {
    const body = this.getBody();

    const block = document.createElement('div');
    block.setAttribute('data-rec-block', '');
    block.style.display = 'flex';
    block.style.flexDirection = 'column';
    block.style.gap = '10px';

    const visible = recs.filter((r) => !r.removed);

    if (visible.length === 0) {
      body.appendChild(block);
      this.scrollToBottom();
      return;
    }

    block.innerHTML = visible.map((rec) => this.renderRecCard(rec)).join('');

    const actionsBar = document.createElement('div');
    actionsBar.className = 'ai-rec-actions-bar';
    actionsBar.innerHTML = `
      <button class="btn btn-outline btn-sm" data-ai-regenerate>Regenerate</button>
      <button class="btn btn-primary btn-sm" style="flex:1" data-ai-add-all>Add selected to cart</button>
    `;
    block.appendChild(actionsBar);

    body.appendChild(block);
    this.wireRecCardEvents(block, recs);
    this.scrollToBottom();
  }

  private renderRecCard(rec: EditableRecommendation): string {
    const confidencePct = Math.round(rec.confidenceScore * 100);
    return `
      <div class="ai-rec-card" data-rec-card data-product-id="${rec.productId}">
        <div class="ai-rec-thumb">${productImage(rec.imageUrl, rec.name)}</div>
        <div class="ai-rec-body">
          <div class="ai-rec-name">${escapeHtml(rec.name)}</div>
          <div class="ai-rec-reason">${escapeHtml(rec.reason)}</div>
          <div class="ai-rec-confidence">
            <div class="ai-rec-confidence-track"><div class="ai-rec-confidence-fill" style="width:${confidencePct}%"></div></div>
            <div class="ai-rec-confidence-label">${confidencePct}% match</div>
          </div>
          <div class="ai-rec-controls">
            <div class="ai-rec-qty">
              <button data-qty-minus aria-label="Decrease quantity">−</button>
              <span data-qty-value>${rec.quantity}</span>
              <button data-qty-plus aria-label="Increase quantity">+</button>
              <span style="color: var(--text-muted); margin-left: 4px;">${formatCurrency(rec.price)} each</span>
            </div>
            <button class="ai-rec-remove" data-rec-remove>Remove</button>
          </div>
        </div>
      </div>
    `;
  }

  private wireRecCardEvents(block: HTMLElement, recs: EditableRecommendation[]): void {
    block.querySelectorAll<HTMLElement>('[data-rec-card]').forEach((card) => {
      const productId = Number(card.dataset.productId);
      const rec = recs.find((r) => r.productId === productId);
      if (!rec) return;

      card.querySelector('[data-qty-minus]')?.addEventListener('click', () => {
        if (rec.quantity > 1) {
          rec.quantity -= 1;
          card.querySelector('[data-qty-value]')!.textContent = String(rec.quantity);
          this.saveSessionState();
        }
      });

      card.querySelector('[data-qty-plus]')?.addEventListener('click', () => {
        rec.quantity += 1;
        card.querySelector('[data-qty-value]')!.textContent = String(rec.quantity);
        this.saveSessionState();
      });

      card.querySelector('[data-rec-remove]')?.addEventListener('click', () => {
        rec.removed = true;
        card.remove();
        this.saveSessionState();
      });
    });

    block.querySelector('[data-ai-regenerate]')?.addEventListener('click', () => {
      this.sendMessage('Please regenerate the recommendations for my last request.');
    });

    block.querySelector('[data-ai-add-all]')?.addEventListener('click', () => this.addSelectedToCart(recs));
  }

  private async addSelectedToCart(recs: EditableRecommendation[]): Promise<void> {
    const selected = recs.filter((r) => !r.removed);
    if (selected.length === 0) {
      showToast('Nothing selected to add.', 'info');
      return;
    }

    try {
      await api.cart.addMultiple(
        selected.map((r) => ({ productId: r.productId, quantity: r.quantity, recommendationReason: r.reason }))
      );
      showToast(`Added ${selected.length} item${selected.length > 1 ? 's' : ''} to your cart.`);
      await refreshCartBadge();
    } catch (err) {
      showToast('Could not add items to cart. Please try again.', 'info');
      console.error(err);
    }
  }

  private saveSessionState(): void {
    const state = {
      isOpen: this.isOpen,
      turns: this.turns
    };
    sessionStorage.setItem('cartgenie_chat_state', JSON.stringify(state));
  }

  private restoreSessionState(): void {
    const raw = sessionStorage.getItem('cartgenie_chat_state');
    if (!raw) return;
    try {
      const state = JSON.parse(raw);
      this.turns = state.turns || [];

      if (this.turns.length > 0) {
        const container = this.root.querySelector('[data-ai-suggestions]');
        if (container) {
          container.innerHTML = '';
        }

        this.turns.forEach((turn: any) => {
          if (turn.type === 'user') {
            this.appendUserMessage(turn.text);
          } else if (turn.type === 'assistant') {
            this.appendAssistantMessage(turn.text);
            if (turn.recs && turn.recs.length > 0) {
              this.renderRecommendations(turn.recs);
            }
          }
        });
      }

      if (state.isOpen) {
        this.open();
      }
    } catch (e) {
      console.error('Failed to restore chat session state:', e);
    }
  }
}
