import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface CreateOrderPayload {
  recipientName: string; phoneNumber: string; shippingAddress: string;
  items: Array<{ productId: number; quantity: number }>;
}
export interface OrderItemDto { productId: number; productName: string; unitPrice: number; quantity: number; }
export interface OrderDto {
  id: number; orderNumber: string; createdAtUtc: string; status: string;
  subtotal: number; shippingCost: number; total: number;
  recipientName: string; shippingAddress: string; items: OrderItemDto[];
  shippingProvider?: string | null; trackingNumber?: string | null; shippedAtUtc?: string | null; deliveredAtUtc?: string | null;
}
@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);
  create(payload: CreateOrderPayload): Observable<OrderDto> { return this.http.post<OrderDto>('/api/orders', payload); }
  mine(): Observable<OrderDto[]> { return this.http.get<OrderDto[]>('/api/orders'); }
}
