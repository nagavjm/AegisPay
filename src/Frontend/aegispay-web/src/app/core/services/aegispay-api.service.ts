import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface CreateOrderRequest {
  customerId: string;
  currency: string;
  items: { productId: string; productName: string; unitPrice: number; quantity: number }[];
}

export interface OrderResponse {
  id: string;
  customerId: string;
  status: string;
  currency: string;
  totalAmount: number;
  createdAtUtc: string;
}

export interface ProcessPaymentRequest {
  orderId: string;
  customerId: string;
  amount: number;
  currency: string;
}

export interface PaymentResponse {
  id: string;
  orderId: string;
  status: string;
  amount: number;
  currency: string;
  providerReference?: string;
  failureReason?: string;
}

@Injectable({ providedIn: 'root' })
export class AegisPayApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiGatewayUrl;

  createOrder(payload: CreateOrderRequest): Observable<OrderResponse> {
    return this.http.post<OrderResponse>(`${this.baseUrl}/orders`, payload);
  }

  getOrder(orderId: string): Observable<OrderResponse> {
    return this.http.get<OrderResponse>(`${this.baseUrl}/orders/${orderId}`);
  }

  processPayment(payload: ProcessPaymentRequest, idempotencyKey: string): Observable<PaymentResponse> {
    const headers = new HttpHeaders({ 'Idempotency-Key': idempotencyKey });
    return this.http.post<PaymentResponse>(`${this.baseUrl}/payments`, payload, { headers });
  }
}
