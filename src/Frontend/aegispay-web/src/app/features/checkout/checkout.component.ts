import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import {
  AegisPayApiService,
  CheckoutValidationResponse,
  SubmitCheckoutResponse
} from '../../core/services/aegispay-api.service';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink],
  template: `
    <section class="panel">
      <div class="header-row">
        <div>
          <h2>Checkout</h2>
          <p class="subtitle">All prices, product statuses, and stock are validated on the backend before payment.</p>
        </div>
        <a routerLink="/cart" class="btn-outline">&larr; Back to Cart</a>
      </div>

      @if (loading()) {
        <p>Validating cart, prices, and inventory...</p>
      } @else if (error()) {
        <p class="error">{{ error() }}</p>
      }

      @if (validation(); as summary) {
        @if (!summary.isValid && summary.validationErrors.length > 0) {
          <div class="alert-error">
            <strong>Checkout validation failed:</strong>
            <ul>
              @for (msg of summary.validationErrors; track msg) {
                <li>{{ msg }}</li>
              }
            </ul>
          </div>
        }

        <div class="checkout-grid">
          <form [formGroup]="form" (ngSubmit)="proceedToPay()" class="address-form">
            <h3>Customer &amp; Delivery Address</h3>

            <label>
              Full Name
              <input formControlName="fullName" />
            </label>
            <label>
              Email
              <input type="email" formControlName="email" />
            </label>
            <label>
              Street Address
              <input formControlName="street" />
            </label>
            <div class="two-col">
              <label>
                City
                <input formControlName="city" />
              </label>
              <label>
                Postal Code
                <input formControlName="postalCode" />
              </label>
            </div>
            <label>
              Country
              <input formControlName="country" />
            </label>

            <div class="pay-actions">
              <button
                type="submit"
                class="btn-primary"
                [disabled]="!summary.isValid || summary.items.length === 0 || form.invalid || submitting()"
              >
                {{ submitting() ? 'Processing Order & Payment...' : 'Proceed to Pay' }}
              </button>

              @if (failedResult(); as failed) {
                <button
                  type="button"
                  class="btn-secondary"
                  [disabled]="submitting()"
                  (click)="retryPayment(failed.orderId)"
                >
                  Retry Payment
                </button>
              }
            </div>
          </form>

          <aside class="summary-card">
            <h3>Order Summary</h3>
            <div class="items">
              @for (item of summary.items; track item.productId) {
                <div class="item-line">
                  <div>
                    <strong>{{ item.productName }}</strong>
                    <div class="muted">Qty: {{ item.quantity }} &times; {{ item.unitPrice | currency: item.currency }}</div>
                  </div>
                  <span>{{ item.lineTotal | currency: item.currency }}</span>
                </div>
              }
            </div>

            <div class="totals">
              <div class="total-row">
                <span>Subtotal</span>
                <span>{{ summary.subtotal | currency: summary.currency }}</span>
              </div>
              @if (summary.discountAmount > 0) {
                <div class="total-row discount">
                  <span>Discount</span>
                  <span>-{{ summary.discountAmount | currency: summary.currency }}</span>
                </div>
              }
              <div class="total-row final">
                <strong>Final Amount</strong>
                <strong>{{ summary.finalAmount | currency: summary.currency }}</strong>
              </div>
            </div>
          </aside>
        </div>
      }
    </section>
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: center; gap: 1rem; flex-wrap: wrap; margin-bottom: 1.25rem; }
    .subtitle { color: #94a3b8; margin: 0.25rem 0 0; font-size: 0.9rem; }
    .alert-error { background: #450a0a; border: 1px solid #991b1b; color: #fecaca; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; }
    .checkout-grid { display: grid; grid-template-columns: 1.2fr 1fr; gap: 1.5rem; align-items: start; }
    @media (max-width: 780px) { .checkout-grid { grid-template-columns: 1fr; } }
    .address-form h3, .summary-card h3 { margin-top: 0; color: #f8fafc; }
    .two-col { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; }
    .summary-card { background: #0f172a; border: 1px solid #334155; border-radius: 8px; padding: 1.25rem; }
    .items { display: grid; gap: 0.75rem; margin-bottom: 1rem; }
    .item-line { display: flex; justify-content: space-between; gap: 0.5rem; font-size: 0.9rem; }
    .muted { color: #94a3b8; font-size: 0.8rem; }
    .totals { border-top: 1px solid #334155; padding-top: 0.75rem; display: grid; gap: 0.5rem; }
    .total-row { display: flex; justify-content: space-between; color: #cbd5e1; }
    .total-row.discount { color: #34d399; }
    .total-row.final { font-size: 1.15rem; color: #38bdf8; border-top: 1px solid #334155; padding-top: 0.5rem; }
    .pay-actions { display: flex; gap: 0.75rem; margin-top: 0.5rem; }
    .btn-primary { background: #10b981; color: #022c22; font-weight: 600; border: none; padding: 0.65rem 1.25rem; border-radius: 6px; cursor: pointer; }
    .btn-secondary { background: #0284c7; color: #fff; font-weight: 600; border: none; padding: 0.65rem 1.25rem; border-radius: 6px; cursor: pointer; }
    .btn-outline { border: 1px solid #475569; color: #e2e8f0; padding: 0.5rem 0.9rem; border-radius: 6px; text-decoration: none; }
    button:disabled { opacity: 0.5; cursor: not-allowed; }
  `]
})
export class CheckoutComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(AegisPayApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly validation = signal<CheckoutValidationResponse | null>(null);
  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly failedResult = signal<SubmitCheckoutResponse | null>(null);
  private idempotencyKey = crypto.randomUUID();

  readonly form = this.fb.nonNullable.group({
    fullName: ['AegisPay Customer', [Validators.required]],
    email: [this.auth.session()?.email ?? 'customer@aegispay.dev', [Validators.required, Validators.email]],
    street: ['100 Cloud Native Way', [Validators.required]],
    city: ['Chennai', [Validators.required]],
    postalCode: ['600001', [Validators.required]],
    country: ['India', [Validators.required]]
  });

  ngOnInit(): void {
    this.validate();
  }

  validate(): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId) return;

    this.loading.set(true);
    this.error.set(null);

    this.api.validateCheckout(customerId).subscribe({
      next: res => {
        this.validation.set(res);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Unable to validate checkout through Ocelot API Gateway.');
        this.loading.set(false);
      }
    });
  }

  proceedToPay(): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId || this.form.invalid) return;

    this.submitting.set(true);
    this.error.set(null);
    this.failedResult.set(null);

    this.api.submitCheckout({
      customerId,
      deliveryAddress: this.form.getRawValue()
    }, this.idempotencyKey).subscribe({
      next: res => {
        this.submitting.set(false);
        if (res.orderStatus === 'Confirmed' || res.paymentStatus === 'Succeeded') {
          this.router.navigate(['/order-confirmation', res.orderId], { state: { checkout: res } });
          return;
        }
        this.failedResult.set(res);
        this.error.set(res.failureReason ?? `Payment status: ${res.paymentStatus}. You can retry payment safely.`);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Checkout submission failed.');
        this.submitting.set(false);
      }
    });
  }

  retryPayment(orderId: string): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId) return;

    this.submitting.set(true);
    this.error.set(null);
    const retryKey = crypto.randomUUID();

    this.api.retryCheckoutPayment(orderId, customerId, retryKey).subscribe({
      next: res => {
        this.submitting.set(false);
        if (res.orderStatus === 'Confirmed' || res.paymentStatus === 'Succeeded') {
          this.router.navigate(['/order-confirmation', res.orderId], { state: { checkout: res } });
          return;
        }
        this.failedResult.set(res);
        this.error.set(res.failureReason ?? 'Payment retry failed.');
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Payment retry failed.');
        this.submitting.set(false);
      }
    });
  }
}
