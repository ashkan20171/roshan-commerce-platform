import { Injectable, computed, signal, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { AuthService } from './auth.service';
import { PRODUCTS, Product } from '../data/products';

export interface CartLine { product: Product; quantity: number; }
interface StoredCartLine { id: number; qty: number; product?: Product; }

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly key = 'roshan-cart';
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly linesState = signal<CartLine[]>(this.load());
  readonly lines = this.linesState.asReadonly();
  readonly count = computed(() => this.linesState().reduce((sum, line) => sum + line.quantity, 0));
  readonly total = computed(() => this.linesState().reduce((sum, line) => sum + line.product.price * line.quantity, 0));

  private load(): CartLine[] {
    try {
      const raw = localStorage.getItem(this.key);
      const stored: StoredCartLine[] = raw ? JSON.parse(raw) : [];
      return stored.map(line => {
        const product = line.product ?? PRODUCTS.find(item => item.id === line.id);
        return product ? { product, quantity: Math.max(1, Math.min(20, Number(line.qty) || 1)) } : null;
      }).filter((line): line is CartLine => line !== null);
    } catch { return []; }
  }
  private persist(): void {
    try {
      localStorage.setItem(this.key, JSON.stringify(this.linesState().map(line => ({
        id: line.product.id, qty: line.quantity, product: line.product
      } satisfies StoredCartLine))));
    } catch { /* Storage may be unavailable; in-memory cart remains usable. */ }
    if (this.auth.isAuthenticated()) {
      const items = this.linesState().map(line => ({ productId: line.product.id, quantity: line.quantity }));
      this.http.put('/api/customer-experience/cart-snapshot', { items }).subscribe({ error: () => undefined });
    }
  }
  add(product: Product): void {
    this.linesState.update(lines => {
      const existing = lines.find(line => line.product.id === product.id);
      if (existing) return lines.map(line => line.product.id === product.id
        ? { ...line, product, quantity: Math.min(20, line.quantity + 1) } : line);
      return [...lines, { product, quantity: 1 }];
    });
    this.persist();
  }
  change(id: number, delta: number): void {
    this.linesState.update(lines => lines.map(line => line.product.id === id
      ? { ...line, quantity: Math.max(1, Math.min(20, line.quantity + delta)) } : line));
    this.persist();
  }
  remove(id: number): void { this.linesState.update(lines => lines.filter(line => line.product.id !== id)); this.persist(); }
  clear(): void { this.linesState.set([]); this.persist(); }
}
