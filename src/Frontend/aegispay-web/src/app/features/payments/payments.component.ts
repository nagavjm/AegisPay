import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AegisPayApiService, PaymentResponse } from '../../core/services/aegispay-api.service';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-payments',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="panel">
      <h2>Process Payment (Idempotent)</h2>
      <form [formGroup]="form" (ngSubmit)="submit()">
        <label>
          Order ID
          <input formControlName="orderId" />
        </label>
        <label>
          Amount (USD)
          <input type="number" formControlName="amount" />
        </label>
        <button type="submit" [disabled]="form.invalid || loading()">
          {{ loading() ? 'Processing...' : 'Pay Now' }}
        </button>
      </form>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      @if (lastPayment(); as pay) {
        <div class="result">
          <strong>Payment:</strong> {{ pay.id }} | Status: {{ pay.status }} | Ref: {{ pay.providerReference ?? pay.failureReason }}
        </div>
      }
    </section>
  `
})
export class PaymentsComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(AegisPayApiService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly lastPayment = signal<PaymentResponse | null>(null);

  readonly form = this.fb.nonNullable.group({
    orderId: [crypto.randomUUID(), [Validators.required]],
    amount: [199, [Validators.required, Validators.min(0.01)]]
  });

  submit(): void {
    const customerId = this.auth.session()?.userId;
    if (!customerId || this.form.invalid) return;

    this.loading.set(true);
    this.error.set(null);
    const val = this.form.getRawValue();
    const idempotencyKey = `web-${crypto.randomUUID()}`;

    this.api.processPayment({
      orderId: val.orderId,
      customerId,
      amount: val.amount,
      currency: 'USD'
    }, idempotencyKey).subscribe({
      next: res => {
        this.lastPayment.set(res);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.detail ?? 'Payment request failed.');
        this.loading.set(false);
      }
    });
  }
}
