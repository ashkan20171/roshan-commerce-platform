import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class WishlistService {
  private readonly key = 'roshan-wishlist';
  private readonly idsState = signal<number[]>(this.load());
  readonly ids = this.idsState.asReadonly();

  private load(): number[] {
    try {
      const parsed: unknown = JSON.parse(localStorage.getItem(this.key) || '[]');
      return Array.isArray(parsed)
        ? [...new Set(parsed.filter((id): id is number => Number.isInteger(id) && id > 0))]
        : [];
    } catch { return []; }
  }
  toggle(id: number): void {
    this.idsState.update(ids => ids.includes(id) ? ids.filter(x => x !== id) : [...ids, id]);
    try { localStorage.setItem(this.key, JSON.stringify(this.idsState())); } catch { /* Keep in-memory state. */ }
  }
  has(id: number): boolean { return this.idsState().includes(id); }
}
