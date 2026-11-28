import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AegisPayApiService, OrderResponse } from '../../core/services/aegispay-api.service';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="panel">
      <h2>Create Order</h2>
      <form [formGroup]="form" (ngSubmit)="submit()">
        <label>
          Product Name
          <input formControlName="productName" />
        </label>
        <label>
          Unit Price (USD)
          <input type="number" formControlName="unitPrice" />
        </label>
        <label>
          Quantity
          <input type="number" formControlName="quantity" />
        </label>
        <button type="submit" [disabled]="form.invalid || loading()">
          {{ loading() ? 'Submitting...' : 'Place Order' }}
        </button>
      </form>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      @if (lastOrder(); as order) {
        <div class="result">
          <strong>Order Created:</strong> {{ order.id }} | Status: {{ order.status }} | Total: {{ order.totalAmount }} {{ order.currency }}
        </div>
      }
    </section>
  `
})
export class OrdersComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(AegisPayApiService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly lastOrder = signal<OrderResponse | null>(null);

  readonly form = this.fb.nonNullable.group({
    productName: ['Enterprise License', [Validators.required]],
    unitPrice: [199, [Validators.required, Validators.min(1)]],
    quantity: [1, [Validators.required, Validators.min(1)]]
  });

  submit(): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId || this.form.invalid) return;

    this.loading.set(true);
    this.error.set(null);
    const val = this.form.getRawValue();

    this.api.createOrder({
      customerId,
      currency: 'USD',
      items: [{
        productId: crypto.randomUUID(),
        productName: val.productName,
        unitPrice: val.unitPrice,
        quantity: val.quantity
      }]
    }).subscribe({
      next: order => {
        this.lastOrder.set(order);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Failed to reach Ocelot API Gateway.');
        this.loading.set(false);
      }
    });
  }
}
