import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AegisPayApiService, OrderResponse, SubmitCheckoutResponse } from '../../core/services/aegispay-api.service';

@Component({
  selector: 'app-order-confirmation',
  standalone: true,
  imports: [CurrencyPipe, RouterLink],
  template: `
    <section class="panel confirm-panel">
      <div class="badge">Order Confirmed</div>
      <h2>Thank you for your order!</h2>

      @if (order(); as o) {
        <div class="details-card">
          <div><strong>Order ID:</strong> {{ o.id }}</div>
          <div><strong>Status:</strong> {{ o.status }}</div>
          <div><strong>Total Paid:</strong> {{ o.totalAmount | currency: o.currency }}</div>
          @if (providerRef()) {
            <div><strong>Payment Reference:</strong> {{ providerRef() }}</div>
          }
        </div>
      } @else {
        @if (checkoutSummary(); as c) {
          <div class="details-card">
            <div><strong>Order ID:</strong> {{ c.orderId }}</div>
            <div><strong>Status:</strong> {{ c.orderStatus }}</div>
            <div><strong>Total Paid:</strong> {{ c.totalAmount | currency: c.currency }}</div>
            @if (c.providerReference) {
              <div><strong>Payment Reference:</strong> {{ c.providerReference }}</div>
            }
          </div>
        } @else {
          <p>Loading order confirmation details...</p>
        }
      }

      <div class="actions">
        <a routerLink="/products" class="btn-primary">Continue Shopping</a>
        <a routerLink="/orders" class="btn-outline">View Orders</a>
      </div>
    </section>
  `,
  styles: [`
    .confirm-panel { text-align: center; }
    .badge { display: inline-block; background: #065f46; color: #a7f3d0; padding: 0.35rem 0.9rem; border-radius: 999px; font-weight: 600; margin-bottom: 0.75rem; }
    .details-card {
      margin: 1.5rem auto; max-width: 520px; text-align: left; background: #0f172a;
      border: 1px solid #334155; border-radius: 8px; padding: 1.25rem; display: grid; gap: 0.5rem;
    }
    .actions { display: flex; justify-content: center; gap: 0.75rem; margin-top: 1.25rem; }
    .btn-primary { background: #10b981; color: #022c22; padding: 0.6rem 1.2rem; border-radius: 6px; text-decoration: none; font-weight: 600; }
    .btn-outline { border: 1px solid #475569; color: #e2e8f0; padding: 0.6rem 1.2rem; border-radius: 6px; text-decoration: none; }
  `]
})
export class OrderConfirmationComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(AegisPayApiService);

  readonly order = signal<OrderResponse | null>(null);
  readonly checkoutSummary = signal<SubmitCheckoutResponse | null>(null);
  readonly providerRef = signal<string | null>(null);

  ngOnInit(): void {
    const state = history.state as { checkout?: SubmitCheckoutResponse };
    if (state?.checkout) {
      this.checkoutSummary.set(state.checkout);
      this.providerRef.set(state.checkout.providerReference ?? null);
    }

    const orderId = this.route.snapshot.paramMap.get('orderId');
    if (orderId) {
      this.api.getOrder(orderId).subscribe({
        next: res => this.order.set(res),
        error: () => {}
      });
    }
  }
}
