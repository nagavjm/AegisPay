import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface ProductResponse {
  id: string;
  sku: string;
  name: string;
  description: string;
  category: string;
  price: number;
  currency: string;
  imageUrl: string;
  isActive: boolean;
  isAvailable: boolean;
  createdAtUtc: string;
}

export interface PagedProductResponse {
  items: ProductResponse[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface ProductQueryParams {
  search?: string;
  category?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}

export interface CartItemResponse {
  cartItemId: string;
  productId: string;
  productName: string;
  imageUrl: string;
  unitPrice: number;
  currency: string;
  quantity: number;
  lineTotal: number;
  addedAtUtc: string;
  updatedAtUtc: string;
}

export interface CartResponse {
  cartId: string;
  customerId: string;
  status: string;
  currency: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  createdAtUtc: string;
  updatedAtUtc?: string;
  expiresAtUtc: string;
  items: CartItemResponse[];
}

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

  getProducts(query: ProductQueryParams = {}): Observable<PagedProductResponse> {
    let params = new HttpParams();
    if (query.search) params = params.set('search', query.search);
    if (query.category) params = params.set('category', query.category);
    if (query.sort) params = params.set('sort', query.sort);
    if (query.page) params = params.set('page', query.page);
    if (query.pageSize) params = params.set('pageSize', query.pageSize);
    return this.http.get<PagedProductResponse>(`${this.baseUrl}/products`, { params });
  }

  getProductCategories(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/products/categories`);
  }

  getProductById(productId: string): Observable<ProductResponse> {
    return this.http.get<ProductResponse>(`${this.baseUrl}/products/${productId}`);
  }

  getCart(customerId: string): Observable<CartResponse> {
    return this.http.get<CartResponse>(`${this.baseUrl}/cart`, {
      params: new HttpParams().set('customerId', customerId)
    });
  }

  addToCart(customerId: string, productId: string, quantity: number): Observable<CartResponse> {
    return this.http.post<CartResponse>(`${this.baseUrl}/cart/items`, {
      customerId,
      productId,
      quantity
    });
  }

  updateCartItemQuantity(customerId: string, productId: string, quantity: number): Observable<CartResponse> {
    return this.http.put<CartResponse>(`${this.baseUrl}/cart/items/${productId}`, {
      customerId,
      quantity
    });
  }

  removeCartItem(customerId: string, productId: string): Observable<CartResponse> {
    return this.http.delete<CartResponse>(`${this.baseUrl}/cart/items/${productId}`, {
      params: new HttpParams().set('customerId', customerId)
    });
  }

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
