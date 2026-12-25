import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ProductCardComponent } from '../shared/product-card.component';
import { Product } from '../data/products';
import { SeoService } from '../core/seo.service';
import { CatalogApiService } from '../core/catalog-api.service';
import { CompareService } from '../core/compare.service';

@Component({
  standalone: true,
  imports: [ProductCardComponent, RouterLink],
  template: `
    <div class="page-head">
      <div class="breadcrumbs"><a routerLink="/">خانه</a><span>/</span><span>فروشگاه</span></div>
      <span class="eyebrow">چیزهای خوب، با دقت انتخاب‌شده</span>
      <h1>فروشگاه روشن</h1><p>برای خانه، برای خودت، برای لحظه‌های کوچک.</p>
    </div>
    <main class="listing-wrap">
      <aside class="filters">
        <h2>دسته‌بندی</h2>
        @for(cat of categories();track cat){<label><input type="checkbox" [checked]="selected().includes(cat)" (change)="toggle(cat)"> {{cat}}</label>}
        <hr>
        <label>حداقل قیمت <strong>{{money(minPrice())}}</strong></label>
        <input class="range" type="range" min="0" max="1000000" step="50000" [value]="minPrice()" (input)="minPrice.set(+$any($event.target).value);apply()">
        <label>حداکثر قیمت <strong>{{money(maxPrice())}}</strong></label>
        <input class="range" type="range" min="200000" max="1000000" step="50000" [value]="maxPrice()" (input)="maxPrice.set(+$any($event.target).value);apply()">
        <button class="text-link" (click)="reset()">پاک کردن فیلترها</button>
      </aside>
      <section class="listing-products">
        <div class="listing-toolbar"><span class="results-count">{{filtered().length}} محصول</span>
          <label>مرتب‌سازی <select (change)="sort($any($event.target).value)">
            <option value="popular">محبوب‌ترین</option><option value="low">ارزان‌ترین</option>
            <option value="high">گران‌ترین</option><option value="name">نام محصول</option>
          </select></label>
        </div>
        @if(loading()){<p role="status">در حال دریافت محصولات از فروشگاه…</p>}
        @if(error()){<p role="alert" class="api-error">{{error()}}</p>}
        <div class="product-grid listing-grid">
          @for(p of filtered();track p.id){<app-product-card [product]="p"/>}
          @empty{ @if(!loading()){<p>محصولی با این مشخصات پیدا نشد.</p>} }
        </div>
      </section>
    </main>`
})
export class ProductsComponent {
  private route = inject(ActivatedRoute);
  private seo = inject(SeoService);
  private catalog = inject(CatalogApiService);
  private compare = inject(CompareService);
  categories = signal<string[]>([]);
  selected = signal<string[]>([]);
  minPrice = signal(0);
  maxPrice = signal(1000000);
  loading = signal(true);
  error = signal('');
  private products: Product[] = [];
  private query = '';
  private sortBy = 'popular';
  filtered = signal<Product[]>([]);

  constructor() {
    this.seo.set('فروشگاه روشن | خرید محصولات منتخب','فهرست محصولات فروشگاه روشن؛ خانه، مراقبت از خود، رایحه و نوشت‌افزار.');
    this.load();
    this.catalog.getCategories().subscribe({
      next: items => this.categories.set(items.map(item => item.name)),
      error: () => this.categories.set(['خانه','مراقبت','رایحه','نوشت‌افزار'])
    });
    this.route.queryParamMap.subscribe(p => {
      const c = p.get('cat');
      this.selected.set(c ? [c] : []);
      this.query = p.get('q') || '';
      this.apply();
    });
  }
  private load(): void {
    this.loading.set(true); this.error.set('');
    this.catalog.getProducts({ page: 1, pageSize: 100 }).subscribe({
      next: items => { this.products = items; this.compare.registerProducts(items); this.loading.set(false); this.apply(); },
      error: () => { this.loading.set(false); this.error.set('ارتباط با سرور برقرار نشد. از اجرای API و اتصال SQL Server مطمئن شو.'); }
    });
  }
  toggle(cat: string): void {
    this.selected.update(v => v.includes(cat) ? v.filter(x => x !== cat) : [...v, cat]);
    this.apply();
  }
  sort(value: string): void { this.sortBy = value; this.apply(); }
  apply(): void {
    let list = this.products.filter(p =>
      (!this.selected().length || this.selected().includes(p.cat)) &&
      p.price >= this.minPrice() && p.price <= this.maxPrice() &&
      (!this.query || p.name.includes(this.query.trim()) || p.cat.includes(this.query.trim()))
    );
    if (this.sortBy === 'low') list = [...list].sort((a,b) => a.price-b.price);
    if (this.sortBy === 'high') list = [...list].sort((a,b) => b.price-a.price);
    if (this.sortBy === 'name') list = [...list].sort((a,b) => a.name.localeCompare(b.name,'fa'));
    this.filtered.set(list);
  }
  reset(): void {
    this.selected.set([]); this.minPrice.set(0); this.maxPrice.set(1000000);
    this.query = ''; this.apply();
  }
  money(n: number): string { return new Intl.NumberFormat('fa-IR').format(n) + ' تومان'; }
}
