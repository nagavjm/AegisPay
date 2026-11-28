import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AegisPayApiService, ProductResponse } from '../../core/services/aegispay-api.service';

@Component({
  selector: 'app-product-details',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, RouterLink],
  template: `
    <section class="panel">
      <a routerLink="/products" class="back-link">&larr; Back to Products</a>

      @if (loading()) {
        <p>Loading product details...</p>
      } @else if (error()) {
        <p class="error">{{ error() }}</p>
      } @else {
        @if (product(); as p) {
          <div class="details-layout">
          <img [src]="p.imageUrl" [alt]="p.name" class="hero-img" />
          <div class="info">
            <span class="category-pill">{{ p.category }} &bull; SKU: {{ p.sku }}</span>
            <h2>{{ p.name }}</h2>
            <p class="price">{{ p.price | currency: p.currency }}</p>
            <p [class]="p.isAvailable ? 'stock-in' : 'stock-out'">
              {{ p.isAvailable ? 'Available for Order' : 'Currently Out of Stock' }}
            </p>
            <p class="full-desc">{{ p.description }}</p>

            <div class="buy-row">
              <label class="qty-label">
                Quantity
                <input type="number" min="1" max="100" [(ngModel)]="quantity" />
              </label>

              <button
                type="button"
                class="btn-primary"
                [disabled]="!p.isAvailable || adding() || quantity < 1"
                (click)="addToCart(p)"
              >
                {{ adding() ? 'Adding to Cart...' : 'Add to Cart' }}
              </button>
            </div>

            @if (feedback()) {
              <p class="badge-success">{{ feedback() }}</p>
            }
          </div>
        </div>
        }
      }
    </section>
  `,
  styles: [`
    .back-link { color: #93c5fd; text-decoration: none; font-size: 0.9rem; display: inline-block; margin-bottom: 1rem; }
    .details-layout { display: grid; grid-template-columns: 1fr 1fr; gap: 1.5rem; align-items: start; }
    @media (max-width: 700px) { .details-layout { grid-template-columns: 1fr; } }
    .hero-img { width: 100%; border-radius: 10px; border: 1px solid #334155; object-fit: cover; }
    .category-pill { background: #0f172a; color: #93c5fd; padding: 0.2rem 0.6rem; border-radius: 999px; font-size: 0.8rem; }
    .info h2 { margin: 0.75rem 0 0.25rem; color: #f8fafc; }
    .price { font-size: 1.5rem; font-weight: 700; color: #38bdf8; margin: 0.5rem 0; }
    .stock-in { color: #34d399; font-weight: 600; }
    .stock-out { color: #f87171; font-weight: 600; }
    .full-desc { color: #cbd5e1; line-height: 1.6; }
    .buy-row { display: flex; align-items: flex-end; gap: 1rem; margin-top: 1.25rem; }
    .qty-label { display: grid; gap: 0.35rem; font-size: 0.85rem; color: #cbd5e1; }
    .qty-label input { width: 80px; padding: 0.5rem; border-radius: 6px; border: 1px solid #475569; background: #0f172a; color: #f8fafc; }
    .btn-primary { background: #10b981; color: #022c22; font-weight: 600; border: none; padding: 0.65rem 1.25rem; border-radius: 6px; cursor: pointer; }
    .btn-primary:disabled { opacity: 0.5; cursor: not-allowed; }
    .badge-success { background: #065f46; color: #a7f3d0; padding: 0.5rem 0.75rem; border-radius: 6px; margin-top: 1rem; }
  `]
})
export class ProductDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(AegisPayApiService);
  private readonly auth = inject(AuthService);

  readonly product = signal<ProductResponse | null>(null);
  readonly loading = signal(false);
  readonly adding = signal(false);
  readonly error = signal<string | null>(null);
  readonly feedback = signal<string | null>(null);
  quantity = 1;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('Invalid product ID.');
      return;
    }

    this.loading.set(true);
    this.api.getProductById(id).subscribe({
      next: p => {
        this.product.set(p);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Product not found.');
        this.loading.set(false);
      }
    });
  }

  addToCart(product: ProductResponse): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId) {
      this.error.set('Please sign in first to add items to your cart.');
      return;
    }

    this.adding.set(true);
    this.feedback.set(null);
    this.error.set(null);

    this.api.addToCart(customerId, product.id, this.quantity).subscribe({
      next: () => {
        this.feedback.set(`Added ${this.quantity} x "${product.name}" to your cart.`);
        this.adding.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to add product to cart.');
        this.adding.set(false);
      }
    });
  }
}
