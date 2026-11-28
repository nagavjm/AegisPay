import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  AegisPayApiService,
  InventoryStockResponse,
  ProductResponse
} from '../../core/services/aegispay-api.service';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CurrencyPipe, FormsModule],
  template: `
    <section class="panel">
      <div class="header-row">
        <div>
          <h2>Admin Dashboard — Catalog &amp; Inventory</h2>
          <p class="subtitle">
            Manage product pricing, stock quantities, availability (In Stock / Out of Stock), and visibility on the home page.
          </p>
        </div>
        <button type="button" class="btn-secondary" (click)="loadProducts()" [disabled]="loading()">
          {{ loading() ? 'Refreshing...' : 'Refresh' }}
        </button>
      </div>

      @if (feedback()) {
        <div class="banner-success">{{ feedback() }}</div>
      }
      @if (error()) {
        <div class="banner-error">{{ error() }}</div>
      }

      @if (loading() && products().length === 0) {
        <p>Loading catalog products...</p>
      } @else {
        <div class="admin-list">
          @for (p of products(); track p.id) {
            <article class="admin-card" [class.hidden-card]="!p.isActive">
              <img [src]="p.imageUrl" [alt]="p.name" class="thumb" />

              <div class="details">
                <div class="title-row">
                  <strong>{{ p.name }}</strong>
                  <span class="sku">{{ p.sku }} &bull; {{ p.category }}</span>
                </div>

                <div class="status-pills">
                  <span [class]="p.isActive ? 'pill-active' : 'pill-hidden'">
                    {{ p.isActive ? 'Visible on Home' : 'Hidden from Home' }}
                  </span>
                  <span [class]="p.isAvailable ? 'pill-instock' : 'pill-outstock'">
                    {{ p.isAvailable ? 'Available' : 'Out of Stock' }}
                  </span>
                  @if (stockMap().get(p.id); as stock) {
                    <span class="pill-stock">
                      Stock: {{ stock.availableQuantity }} (Reserved: {{ stock.reservedQuantity }})
                    </span>
                  } @else {
                    <span class="pill-stock">Stock: Not initialized</span>
                  }
                </div>

                <div class="controls-row">
                  <div class="control-group">
                    <label>Price ({{ p.currency }})</label>
                    <input
                      type="number"
                      min="0.01"
                      step="0.01"
                      [ngModel]="priceEdits.get(p.id) ?? p.price"
                      (ngModelChange)="priceEdits.set(p.id, +$event)"
                    />
                    <button
                      type="button"
                      class="btn-primary"
                      [disabled]="busyId() === p.id"
                      (click)="savePrice(p)"
                    >
                      Update Price
                    </button>
                  </div>

                  <div class="control-group">
                    <label>Add Stock Qty</label>
                    <input
                      type="number"
                      min="1"
                      step="1"
                      [ngModel]="restockEdits.get(p.id) ?? 10"
                      (ngModelChange)="restockEdits.set(p.id, +$event)"
                    />
                    <button
                      type="button"
                      class="btn-secondary"
                      [disabled]="busyId() === p.id"
                      (click)="increaseStock(p)"
                    >
                      + Increase Qty
                    </button>
                  </div>

                  <div class="toggle-group">
                    <button
                      type="button"
                      [class]="p.isAvailable ? 'btn-warn' : 'btn-primary'"
                      [disabled]="busyId() === p.id"
                      (click)="toggleAvailability(p)"
                    >
                      {{ p.isAvailable ? 'Mark Out of Stock' : 'Mark Available' }}
                    </button>

                    <button
                      type="button"
                      [class]="p.isActive ? 'btn-danger' : 'btn-outline'"
                      [disabled]="busyId() === p.id"
                      (click)="toggleVisibility(p)"
                    >
                      {{ p.isActive ? 'Hide from Home' : 'Show on Home' }}
                    </button>
                  </div>
                </div>

                <div class="current-price">
                  Current Catalog Price: <strong>{{ p.price | currency: p.currency }}</strong>
                </div>
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: flex-start; gap: 1rem; margin-bottom: 1.25rem; }
    .subtitle { color: #94a3b8; margin: 0.25rem 0 0; font-size: 0.9rem; }
    .banner-success { background: #065f46; color: #a7f3d0; padding: 0.65rem 1rem; border-radius: 6px; margin-bottom: 1rem; }
    .banner-error { background: #7f1d1d; color: #fecaca; padding: 0.65rem 1rem; border-radius: 6px; margin-bottom: 1rem; }
    .admin-list { display: grid; gap: 1rem; }
    .admin-card {
      display: grid; grid-template-columns: 96px 1fr; gap: 1rem; align-items: start;
      background: #0f172a; border: 1px solid #334155; border-radius: 10px; padding: 1rem;
    }
    .admin-card.hidden-card { opacity: 0.72; border-style: dashed; }
    @media (max-width: 720px) { .admin-card { grid-template-columns: 1fr; } }
    .thumb { width: 96px; height: 72px; object-fit: cover; border-radius: 6px; background: #1e293b; }
    .details { display: grid; gap: 0.6rem; }
    .title-row { display: flex; justify-content: space-between; flex-wrap: wrap; gap: 0.5rem; }
    .sku { color: #94a3b8; font-size: 0.8rem; }
    .status-pills { display: flex; gap: 0.5rem; flex-wrap: wrap; font-size: 0.75rem; font-weight: 600; }
    .pill-active { background: #065f46; color: #a7f3d0; padding: 0.2rem 0.55rem; border-radius: 999px; }
    .pill-hidden { background: #475569; color: #e2e8f0; padding: 0.2rem 0.55rem; border-radius: 999px; }
    .pill-instock { background: #0c4a6e; color: #7dd3fc; padding: 0.2rem 0.55rem; border-radius: 999px; }
    .pill-outstock { background: #7f1d1d; color: #fecaca; padding: 0.2rem 0.55rem; border-radius: 999px; }
    .pill-stock { background: #1e293b; color: #cbd5e1; padding: 0.2rem 0.55rem; border-radius: 999px; border: 1px solid #334155; }
    .controls-row { display: flex; flex-wrap: wrap; gap: 0.9rem; align-items: flex-end; margin-top: 0.25rem; }
    .control-group { display: flex; align-items: center; gap: 0.45rem; flex-wrap: wrap; }
    .control-group label { font-size: 0.8rem; color: #94a3b8; }
    .control-group input { width: 92px; padding: 0.4rem 0.5rem; border-radius: 6px; border: 1px solid #475569; background: #1e293b; color: #f8fafc; }
    .toggle-group { display: flex; gap: 0.5rem; flex-wrap: wrap; margin-left: auto; }
    .current-price { font-size: 0.82rem; color: #94a3b8; }
    button { padding: 0.45rem 0.8rem; border-radius: 6px; font-weight: 600; cursor: pointer; border: none; font-size: 0.82rem; }
    button:disabled { opacity: 0.5; cursor: not-allowed; }
    .btn-primary { background: #10b981; color: #022c22; }
    .btn-secondary { background: #0284c7; color: #fff; }
    .btn-warn { background: #d97706; color: #fff; }
    .btn-danger { background: #991b1b; color: #fecaca; }
    .btn-outline { background: transparent; border: 1px solid #475569; color: #e2e8f0; }
  `]
})
export class AdminComponent implements OnInit {
  private readonly api = inject(AegisPayApiService);

  readonly products = signal<ProductResponse[]>([]);
  readonly stockMap = signal<Map<string, InventoryStockResponse>>(new Map());
  readonly loading = signal(false);
  readonly busyId = signal<string | null>(null);
  readonly feedback = signal<string | null>(null);
  readonly error = signal<string | null>(null);

  readonly priceEdits = new Map<string, number>();
  readonly restockEdits = new Map<string, number>();

  ngOnInit(): void {
    this.loadProducts();
  }

  loadProducts(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getAllProductsAdmin().subscribe({
      next: res => {
        this.products.set(res.items);
        for (const p of res.items) {
          this.priceEdits.set(p.id, p.price);
          if (!this.restockEdits.has(p.id)) {
            this.restockEdits.set(p.id, 10);
          }
          this.loadStock(p.id);
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to load products.');
        this.loading.set(false);
      }
    });
  }

  private loadStock(productId: string): void {
    this.api.getInventoryStock(productId).subscribe({
      next: stock => {
        const next = new Map(this.stockMap());
        next.set(productId, stock);
        this.stockMap.set(next);
      },
      error: () => {}
    });
  }

  savePrice(p: ProductResponse): void {
    const newPrice = this.priceEdits.get(p.id) ?? p.price;
    if (newPrice <= 0) {
      this.error.set('Price must be greater than zero.');
      return;
    }

    this.busyId.set(p.id);
    this.feedback.set(null);
    this.error.set(null);

    this.api.updateProduct(p.id, {
      name: p.name,
      description: p.description,
      category: p.category,
      price: newPrice,
      currency: p.currency,
      imageUrl: p.imageUrl,
      isAvailable: p.isAvailable
    }).subscribe({
      next: updated => {
        this.replaceProduct(updated);
        this.feedback.set(`Updated price for "${updated.name}" to ${updated.price} ${updated.currency}.`);
        this.busyId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to update product price.');
        this.busyId.set(null);
      }
    });
  }

  increaseStock(p: ProductResponse): void {
    const qty = this.restockEdits.get(p.id) ?? 10;
    if (qty <= 0) {
      this.error.set('Restock quantity must be greater than zero.');
      return;
    }

    this.busyId.set(p.id);
    this.feedback.set(null);
    this.error.set(null);

    this.api.restockInventory(p.id, qty, p.sku, p.name, p.price).subscribe({
      next: stock => {
        const next = new Map(this.stockMap());
        next.set(p.id, stock);
        this.stockMap.set(next);
        this.feedback.set(`Increased stock for "${p.name}" by ${qty}. Available: ${stock.availableQuantity}.`);
        this.busyId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to increase stock.');
        this.busyId.set(null);
      }
    });
  }

  toggleAvailability(p: ProductResponse): void {
    const nextAvailable = !p.isAvailable;
    this.busyId.set(p.id);
    this.feedback.set(null);
    this.error.set(null);

    this.api.updateProduct(p.id, {
      name: p.name,
      description: p.description,
      category: p.category,
      price: p.price,
      currency: p.currency,
      imageUrl: p.imageUrl,
      isAvailable: nextAvailable
    }).subscribe({
      next: updated => {
        this.replaceProduct(updated);
        this.feedback.set(`"${updated.name}" marked as ${updated.isAvailable ? 'Available' : 'Out of Stock'}.`);
        this.busyId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to update product availability.');
        this.busyId.set(null);
      }
    });
  }

  toggleVisibility(p: ProductResponse): void {
    this.busyId.set(p.id);
    this.feedback.set(null);
    this.error.set(null);

    const req$ = p.isActive ? this.api.deactivateProduct(p.id) : this.api.activateProduct(p.id);
    req$.subscribe({
      next: () => {
        this.replaceProduct({ ...p, isActive: !p.isActive });
        this.feedback.set(`"${p.name}" is now ${!p.isActive ? 'visible on' : 'hidden from'} the home page.`);
        this.busyId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to update product visibility.');
        this.busyId.set(null);
      }
    });
  }

  private replaceProduct(updated: ProductResponse): void {
    this.products.set(this.products().map(item => (item.id === updated.id ? updated : item)));
  }
}
