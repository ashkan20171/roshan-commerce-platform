import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import { ApiProduct, fromApiProduct } from './catalog-api.service';
import { Product } from '../data/products';

export interface AssistantReply { answer: string; products: ApiProduct[]; engine: string; isGenerativeAi: boolean; }
@Injectable({ providedIn: 'root' })
export class EngagementService {
  private readonly http = inject(HttpClient);
  subscribe(email: string, consent: boolean): Observable<{ message: string }> { return this.http.post<{ message: string }>('/api/engagement/newsletter/subscribe', { email, consent }); }
  recommend(message: string): Observable<{ answer: string; products: Product[]; engine: string; isGenerativeAi: boolean }> {
    return this.http.post<AssistantReply>('/api/assistant/recommend', { message }).pipe(map(result => ({ ...result, products: result.products.map(fromApiProduct) })));
  }
}
