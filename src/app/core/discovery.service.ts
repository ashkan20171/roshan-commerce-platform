import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import { ApiProduct, fromApiProduct } from './catalog-api.service';
import { Product } from '../data/products';

export interface Campaign {
  id: number; title: string; subtitle: string; description: string;
  imageUrl: string | null; couponCode: string | null; callToAction: string;
  targetUrl: string; endsAtUtc: string;
}
@Injectable({ providedIn: 'root' })
export class DiscoveryService {
  private readonly http = inject(HttpClient);
  search(query: string): Observable<Product[]> {
    const params = new HttpParams().set('q', query.trim()).set('take', '30');
    return this.http.get<ApiProduct[]>('/api/discovery/search', { params }).pipe(map(items => items.map(fromApiProduct)));
  }
  recommendations(): Observable<Product[]> {
    return this.http.get<ApiProduct[]>('/api/discovery/recommendations').pipe(map(items => items.map(fromApiProduct)));
  }
  campaigns(): Observable<Campaign[]> { return this.http.get<Campaign[]>('/api/discovery/campaigns'); }
}
