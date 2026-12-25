import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { Product } from '../data/products';

export interface ApiProduct {
  id: number; name: string; slug: string; description: string; price: number;
  compareAtPrice: number | null; tone: string; imageUrl: string | null;
  stockQuantity: number; isFeatured: boolean; category: string; categorySlug: string;
}
export interface ApiCategory { id: number; name: string; slug: string; productCount: number; }
export interface ProductQuery {
  q?: string; category?: string; minPrice?: number; maxPrice?: number;
  sort?: 'popular' | 'price-asc' | 'price-desc' | 'name'; page?: number; pageSize?: number;
}
export function fromApiProduct(p: ApiProduct): Product {
  return {
    id: p.id, name: p.name, cat: p.category, price: p.price,
    ...(p.compareAtPrice ? { old: p.compareAtPrice } : {}),
    tone: p.tone, description: p.description, slug: p.slug,
    stockQuantity: p.stockQuantity, imageUrl: p.imageUrl
  };
}
@Injectable({ providedIn: 'root' })
export class CatalogApiService {
  private readonly http = inject(HttpClient);
  getProducts(query: ProductQuery = {}): Observable<Product[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') params = params.set(key, String(value));
    }
    return this.http.get<ApiProduct[]>('/api/products', { params }).pipe(map(items => items.map(fromApiProduct)));
  }
  getProduct(id: number): Observable<Product> {
    return this.http.get<ApiProduct>(`/api/products/${id}`).pipe(map(fromApiProduct));
  }
  getProductBySlug(slug: string): Observable<Product> {
    return this.http.get<ApiProduct>(`/api/products/slug/${encodeURIComponent(slug)}`).pipe(map(fromApiProduct));
  }
  getCategories(): Observable<ApiCategory[]> {
    return this.http.get<ApiCategory[]>('/api/categories');
  }
}
