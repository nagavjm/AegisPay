import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AegisPayApiService, InventoryStockResponse, ProductResponse } from '../../core/services/aegispay-api.service';

@Component({
  selector: 'app-product-listing',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, RouterLink],
  template: `
    <section class="panel">
      <div class="header-row">
        <div>
          <h2>Product Catalog</h2>
          <p class="subtitle">Browse active products through Ocelot API Gateway</p>
        </div>
        @if (feedback()) {
          <span class="badge-success">{{ feedback() }}</span>
        }
      </div>

      <div class="filters">
        <input
          type="search"
          placeholder="Search products..."
          [(ngModel)]="search"
          (keyup.enter)="applyFilters()"
        />

        <select [(ngModel)]="selectedCategory" (change)="applyFilters()">
          <option value="">All Categories</option>
          @for (cat of categories(); track cat) {
            <option [value]="cat">{{ cat }}</option>
          }
        </select>

        <select [(ngModel)]="sortBy" (change)="applyFilters()">
          <option value="">Sort: Name (A-Z)</option>
          <option value="price_asc">Price: Low to High</option>
          <option value="price_desc">Price: High to Low</option>
        </select>

        <button type="button" class="btn-secondary" (click)="applyFilters()">Search</button>
      </div>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      @if (loading()) {
        <p>Loading products...</p>
      } @else if (products().length === 0) {
        <p class="subtitle">No active products match your criteria.</p>
      } @else {
        <div class="product-grid">
          @for (product of products(); track product.id) {
            <article class="product-card">
              <img [src]="product.imageUrl" [alt]="product.name" class="product-img" />
              <div class="product-body">
                <div class="meta-row">
                  <span class="category-pill">{{ product.category }}</span>
                  <span [class]="stockBadgeClass(product)">
                    {{ stockBadgeText(product) }}
                  </span>
                </div>
                <h3>{{ product.name }}</h3>
                <p class="desc">{{ product.description }}</p>
                <div class="price-row">
                  <strong>{{ product.price | currency: product.currency }}</strong>
                </div>
                <div class="actions">
                  <a [routerLink]="['/products', product.id]" class="btn-outline">View Details</a>
                  <button
                    type="button"
                    class="btn-primary"
                    [disabled]="isOutOfStock(product) || addingId() === product.id"
                    (click)="addToCart(product)"
                  >
                    {{ addingId() === product.id ? 'Adding...' : 'Add to Cart' }}
                  </button>
                </div>
              </div>
            </article>
          }
        </div>

        <div class="pagination">
          <button type="button" [disabled]="page() <= 1" (click)="changePage(page() - 1)">Previous</button>
          <span>Page {{ page() }} of {{ totalPages() }} ({{ totalCount() }} items)</span>
          <button type="button" [disabled]="page() >= totalPages()" (click)="changePage(page() + 1)">Next</button>
        </div>
      }
    </section>
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: center; gap: 1rem; flex-wrap: wrap; }
    .subtitle { color: #94a3b8; margin: 0.25rem 0 0; font-size: 0.9rem; }
    .badge-success { background: #065f46; color: #a7f3d0; padding: 0.35rem 0.75rem; border-radius: 6px; font-size: 0.85rem; }
    .filters { display: flex; gap: 0.75rem; flex-wrap: wrap; margin: 1.25rem 0; }
    .filters input, .filters select {
      padding: 0.55rem 0.75rem; border-radius: 6px; border: 1px solid #475569;
      background: #0f172a; color: #f8fafc; min-width: 160px;
    }
    .filters input { flex: 1; }
    .product-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(240px, 1fr)); gap: 1.25rem; }
    .product-card {
      background: #0f172a; border: 1px solid #334155; border-radius: 10px; overflow: hidden;
      display: flex; flex-direction: column;
    }
    .product-img { width: 100%; height: 160px; object-fit: cover; background: #1e293b; }
    .product-body { padding: 1rem; display: flex; flex-direction: column; gap: 0.5rem; flex: 1; }
    .meta-row { display: flex; justify-content: space-between; align-items: center; font-size: 0.75rem; }
    .category-pill { background: #1e293b; color: #93c5fd; padding: 0.15rem 0.5rem; border-radius: 999px; }
    .stock-in { color: #34d399; font-weight: 600; }
    .stock-low { color: #fbbf24; font-weight: 700; }
    .stock-out { color: #f87171; font-weight: 600; }
    .product-body h3 { margin: 0.25rem 0 0; font-size: 1.05rem; color: #f8fafc; }
    .desc { color: #94a3b8; font-size: 0.85rem; margin: 0; flex: 1; }
    .price-row { font-size: 1.15rem; color: #38bdf8; margin-top: 0.25rem; }
    .actions { display: flex; gap: 0.5rem; margin-top: 0.5rem; }
    .btn-primary, .btn-secondary, .btn-outline {
      padding: 0.5rem 0.75rem; border-radius: 6px; font-size: 0.85rem; font-weight: 600; cursor: pointer; text-decoration: none; text-align: center;
    }
    .btn-primary { background: #10b981; color: #022c22; border: none; flex: 1; }
    .btn-primary:disabled { opacity: 0.5; cursor: not-allowed; }
    .btn-secondary { background: #0284c7; color: #fff; border: none; }
    .btn-outline { border: 1px solid #475569; color: #e2e8f0; background: transparent; }
    .pagination { display: flex; justify-content: center; align-items: center; gap: 1rem; margin-top: 1.5rem; }
    .pagination button {
      background: #334155; color: #f8fafc; border: none; padding: 0.45rem 0.85rem; border-radius: 6px; cursor: pointer;
    }
    .pagination button:disabled { opacity: 0.4; cursor: not-allowed; }
  `]
})
export class ProductListingComponent implements OnInit {
  private readonly api = inject(AegisPayApiService);
  private readonly auth = inject(AuthService);

  readonly products = signal<ProductResponse[]>([]);
  readonly stockMap = signal<Map<string, InventoryStockResponse>>(new Map());
  readonly categories = signal<string[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly feedback = signal<string | null>(null);
  readonly addingId = signal<string | null>(null);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly totalCount = signal(0);

  search = '';
  selectedCategory = '';
  sortBy = '';

  ngOnInit(): void {
    this.loadCategories();
    this.loadProducts();
  }

  loadCategories(): void {
    this.api.getProductCategories().subscribe({
      next: cats => this.categories.set(cats),
      error: () => {}
    });
  }

  loadProducts(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getProducts({
      search: this.search.trim() || undefined,
      category: this.selectedCategory || undefined,
      sort: this.sortBy || undefined,
      page: this.page(),
      pageSize: 6
    }).subscribe({
      next: res => {
        this.products.set(res.items);
        this.totalPages.set(res.totalPages);
        this.totalCount.set(res.totalCount);
        this.loading.set(false);
        for (const p of res.items) {
          this.api.getInventoryStock(p.id).subscribe({
            next: stock => {
              const next = new Map(this.stockMap());
              next.set(p.id, stock);
              this.stockMap.set(next);
            },
            error: () => {}
          });
        }
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Unable to load products through Ocelot API Gateway.');
        this.loading.set(false);
      }
    });
  }

  applyFilters(): void {
    this.page.set(1);
    this.loadProducts();
  }

  changePage(newPage: number): void {
    this.page.set(newPage);
    this.loadProducts();
  }

  isOutOfStock(product: ProductResponse): boolean {
    if (!product.isAvailable) return true;
    const stock = this.stockMap().get(product.id);
    return stock !== undefined && stock.availableQuantity <= 0;
  }

  stockBadgeText(product: ProductResponse): string {
    if (!product.isAvailable) return 'Out of Stock';
    const stock = this.stockMap().get(product.id);
    if (stock === undefined) return 'In Stock';
    if (stock.availableQuantity <= 0) return 'Out of Stock';
    if (stock.availableQuantity < 10) return `${stock.availableQuantity} left`;
    return 'In Stock';
  }

  stockBadgeClass(product: ProductResponse): string {
    if (!product.isAvailable) return 'stock-out';
    const stock = this.stockMap().get(product.id);
    if (stock === undefined) return 'stock-in';
    if (stock.availableQuantity <= 0) return 'stock-out';
    if (stock.availableQuantity < 10) return 'stock-low';
    return 'stock-in';
  }

  addToCart(product: ProductResponse): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId) {
      this.error.set('Please sign in first to add items to your cart.');
      return;
    }

    this.addingId.set(product.id);
    this.feedback.set(null);
    this.error.set(null);

    this.api.addToCart(customerId, product.id, 1).subscribe({
      next: () => {
        this.feedback.set(`Added "${product.name}" to cart.`);
        this.addingId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to add item to cart.');
        this.addingId.set(null);
      }
    });
  }
}
