import { Injectable, computed, signal } from '@angular/core';
import { PRODUCTS, Product } from '../data/products';

@Injectable({ providedIn: 'root' })
export class CompareService {
  private readonly storageKey = 'roshan-compare';
  private readonly idsState = signal<number[]>(this.load());
  private readonly productCache = signal<Map<number, Product>>(new Map(PRODUCTS.map(p => [p.id, p])));
  readonly ids = this.idsState.asReadonly();
  readonly products = computed(() => this.idsState()
    .map(id => this.productCache().get(id))
    .filter((product): product is Product => !!product));
  readonly count = computed(() => this.idsState().length);
  readonly limit = 3;

  registerProducts(products: Product[]): void {
    this.productCache.update(current => {
      const next = new Map(current);
      for (const product of products) next.set(product.id, product);
      return next;
    });
  }
  has(id: number): boolean { return this.idsState().includes(id); }
  toggle(id: number): boolean {
    if (this.has(id)) {
      this.idsState.update(ids => ids.filter(item => item !== id));
      this.persist(); return false;
    }
    if (this.idsState().length >= this.limit) return false;
    this.idsState.update(ids => [...ids, id]);
    this.persist(); return true;
  }
  remove(id: number): void { this.idsState.update(ids => ids.filter(item => item !== id)); this.persist(); }
  clear(): void { this.idsState.set([]); this.persist(); }
  private load(): number[] {
    try {
      const value: unknown = JSON.parse(localStorage.getItem(this.storageKey) || '[]');
      if (!Array.isArray(value)) return [];
      return [...new Set(value.filter((id): id is number => Number.isInteger(id) && id > 0))].slice(0, this.limit);
    } catch { return []; }
  }
  private persist(): void {
    try { localStorage.setItem(this.storageKey, JSON.stringify(this.idsState())); } catch { /* Storage may be unavailable. */ }
  }
}
