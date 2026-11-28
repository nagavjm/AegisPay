import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AegisPayApiService, CartItemResponse, CartResponse } from '../../core/services/aegispay-api.service';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, RouterLink],
  template: `
    <section class="panel">
      <div class="header-row">
        <div>
          <h2>Shopping Cart</h2>
          <p class="subtitle">Review your items before proceeding to checkout (no order is created yet).</p>
        </div>
        <a routerLink="/products" class="btn-outline">Continue Shopping</a>
      </div>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      @if (loading()) {
        <p>Loading your cart...</p>
      } @else if (!cart() || cart()!.items.length === 0) {
        <div class="empty-state">
          <p>Your shopping cart is empty.</p>
          <a routerLink="/products" class="btn-primary">Browse Products</a>
        </div>
      } @else {
        <div class="cart-list">
          @for (item of cart()!.items; track item.cartItemId) {
            <article class="cart-row">
              <img [src]="item.imageUrl" [alt]="item.productName" class="thumb" />
              <div class="item-info">
                <h3>{{ item.productName }}</h3>
                <span class="unit-price">Unit: {{ item.unitPrice | currency: item.currency }}</span>
              </div>

              <div class="qty-controls">
                <input
                  type="number"
                  min="1"
                  max="1000"
                  [ngModel]="item.quantity"
                  (ngModelChange)="onQuantityEdit(item, $event)"
                />
                <button
                  type="button"
                  class="btn-secondary"
                  [disabled]="busyProductId() === item.productId"
                  (click)="updateQuantity(item)"
                >
                  Update
                </button>
              </div>

              <div class="line-total">
                <strong>{{ item.lineTotal | currency: item.currency }}</strong>
              </div>

              <button
                type="button"
                class="btn-danger"
                [disabled]="busyProductId() === item.productId"
                (click)="removeItem(item)"
              >
                Remove
              </button>
            </article>
          }
        </div>

        <div class="summary-box">
          <div class="summary-line">
            <span>Subtotal</span>
            <span>{{ cart()!.subtotal | currency: cart()!.currency }}</span>
          </div>
          @if (cart()!.discountAmount > 0) {
            <div class="summary-line discount">
              <span>Discount</span>
              <span>-{{ cart()!.discountAmount | currency: cart()!.currency }}</span>
            </div>
          }
          <div class="summary-line total">
            <strong>Final Amount</strong>
            <strong>{{ cart()!.totalAmount | currency: cart()!.currency }}</strong>
          </div>

          <div class="summary-actions">
            <button type="button" class="btn-outline" (click)="continueShopping()">Continue Shopping</button>
            <button type="button" class="btn-primary" (click)="proceedToCheckout()">Proceed to Checkout</button>
          </div>
        </div>
      }
    </section>
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: center; gap: 1rem; flex-wrap: wrap; margin-bottom: 1.25rem; }
    .subtitle { color: #94a3b8; margin: 0.25rem 0 0; font-size: 0.9rem; }
    .empty-state { text-align: center; padding: 2rem 1rem; color: #94a3b8; }
    .cart-list { display: grid; gap: 0.9rem; }
    .cart-row {
      display: grid; grid-template-columns: 72px 1fr auto auto auto; gap: 1rem; align-items: center;
      padding: 0.9rem; background: #0f172a; border: 1px solid #334155; border-radius: 8px;
    }
    @media (max-width: 720px) { .cart-row { grid-template-columns: 60px 1fr; } }
    .thumb { width: 72px; height: 56px; object-fit: cover; border-radius: 6px; background: #1e293b; }
    .item-info h3 { margin: 0; font-size: 1rem; color: #f8fafc; }
    .unit-price { font-size: 0.85rem; color: #94a3b8; }
    .qty-controls { display: flex; gap: 0.5rem; align-items: center; }
    .qty-controls input { width: 68px; padding: 0.45rem; border-radius: 6px; border: 1px solid #475569; background: #1e293b; color: #f8fafc; }
    .line-total { min-width: 90px; text-align: right; color: #38bdf8; }
    .summary-box {
      margin-top: 1.5rem; padding: 1.25rem; background: #0f172a; border: 1px solid #334155; border-radius: 8px;
      display: grid; gap: 0.65rem;
    }
    .summary-line { display: flex; justify-content: space-between; color: #cbd5e1; }
    .summary-line.discount { color: #34d399; }
    .summary-line.total { font-size: 1.15rem; color: #f8fafc; border-top: 1px solid #334155; padding-top: 0.65rem; }
    .summary-actions { display: flex; justify-content: flex-end; gap: 0.75rem; margin-top: 0.75rem; flex-wrap: wrap; }
    .btn-primary, .btn-secondary, .btn-outline, .btn-danger {
      padding: 0.55rem 1rem; border-radius: 6px; font-weight: 600; cursor: pointer; text-decoration: none; border: none; font-size: 0.9rem;
    }
    .btn-primary { background: #10b981; color: #022c22; }
    .btn-secondary { background: #0284c7; color: #fff; }
    .btn-outline { border: 1px solid #475569; color: #e2e8f0; background: transparent; }
    .btn-danger { background: #7f1d1d; color: #fecaca; }
    button:disabled { opacity: 0.5; cursor: not-allowed; }
  `]
})
export class CartComponent implements OnInit {
  private readonly api = inject(AegisPayApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly cart = signal<CartResponse | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly busyProductId = signal<string | null>(null);
  private readonly pendingQuantities = new Map<string, number>();

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId) return;

    this.loading.set(true);
    this.error.set(null);

    this.api.getCart(customerId).subscribe({
      next: res => {
        this.cart.set(res);
        this.pendingQuantities.clear();
        for (const item of res.items) {
          this.pendingQuantities.set(item.productId, item.quantity);
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Unable to load shopping cart.');
        this.loading.set(false);
      }
    });
  }

  onQuantityEdit(item: CartItemResponse, value: number): void {
    this.pendingQuantities.set(item.productId, Number(value));
  }

  updateQuantity(item: CartItemResponse): void {
    const customerId = this.auth.session()?.userId;
    const qty = this.pendingQuantities.get(item.productId) ?? item.quantity;
    if (!customerId || qty < 1) {
      this.error.set('Quantity must be greater than zero.');
      return;
    }

    this.busyProductId.set(item.productId);
    this.error.set(null);

    this.api.updateCartItemQuantity(customerId, item.productId, qty).subscribe({
      next: updated => {
        this.cart.set(updated);
        this.busyProductId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to update quantity.');
        this.busyProductId.set(null);
      }
    });
  }

  removeItem(item: CartItemResponse): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId) return;

    this.busyProductId.set(item.productId);
    this.error.set(null);

    this.api.removeCartItem(customerId, item.productId).subscribe({
      next: updated => {
        this.cart.set(updated);
        this.busyProductId.set(null);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to remove item.');
        this.busyProductId.set(null);
      }
    });
  }

  continueShopping(): void {
    this.router.navigate(['/products']);
  }

  proceedToCheckout(): void {
    this.router.navigate(['/checkout']);
  }
}
