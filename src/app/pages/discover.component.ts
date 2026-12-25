import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Product } from '../data/products';
import { DiscoveryService, Campaign } from '../core/discovery.service';
import { ProductCardComponent } from '../shared/product-card.component';
import { SeoService } from '../core/seo.service';

@Component({
  standalone: true,
  imports: [FormsModule, RouterLink, ProductCardComponent],
  template: `
    <main class="discover-page" dir="rtl">
      <section class="discover-hero">
        <span class="eyebrow">کشف انتخاب‌های تازه</span>
        <h1>چی توی ذهنته؟</h1>
        <p>با چند کلمه جست‌وجو کن؛ روشن محصولات نزدیک به خواسته‌ات را پیدا می‌کند.</p>
        <form class="discover-search" (ngSubmit)="search()">
          <input name="query" [(ngModel)]="query" minlength="2" required placeholder="مثلاً هدیه برای خانه، رایحه ملایم یا مراقبت پوست…" aria-label="عبارت جست‌وجو" />
          <button class="btn" [disabled]="loading()">{{loading()?'در حال جست‌وجو…':'پیدا کن'}}</button>
        </form>
        <div class="search-hints"><span>ایده‌ها:</span><button type="button" (click)="quick('هدیه')">هدیه</button><button type="button" (click)="quick('رایحه آرامش‌بخش')">رایحه آرامش‌بخش</button><button type="button" (click)="quick('مراقبت پوست')">مراقبت پوست</button></div>
      </section>
      @if(error()){<p class="api-error" role="alert">{{error()}}</p>}
      @if(searched()){<section class="discover-section"><div class="section-heading"><div><span class="eyebrow">نتیجه جست‌وجو</span><h2>پیشنهادها برای «{{lastQuery()}}»</h2></div><span>{{results().length}} محصول</span></div><div class="product-grid">@for(p of results();track p.id){<app-product-card [product]="p"/>}@empty{<p class="discover-empty">نتیجه‌ای پیدا نشد. عبارت دیگری را امتحان کن.</p>}</div></section>}
      <section class="discover-section"><div class="section-heading"><div><span class="eyebrow">انتخاب‌های متناسب</span><h2>شاید این‌ها را دوست داشته باشی</h2><p>پیشنهادها بر اساس محصولات موجود و دسته‌بندی سفارش‌های قبلی تنظیم می‌شوند.</p></div></div><div class="product-grid">@for(p of recommendations();track p.id){<app-product-card [product]="p"/>}@empty{<p>در حال آماده‌سازی پیشنهادها…</p>}</div></section>
      @if(campaigns().length){<section class="discover-section"><div class="section-heading"><div><span class="eyebrow">خبرهای روشن</span><h2>کمپین‌ها و پیشنهادهای فعال</h2></div></div><div class="campaign-grid">@for(c of campaigns();track c.id){<article class="campaign-card">@if(c.imageUrl){<img [src]="c.imageUrl" [alt]="c.title" loading="lazy"/>}<div><span class="eyebrow">پیشنهاد ویژه</span><h3>{{c.title}}</h3><strong>{{c.subtitle}}</strong><p>{{c.description}}</p>@if(c.couponCode){<code>{{c.couponCode}}</code>}<a class="btn" [routerLink]="c.targetUrl">{{c.callToAction}}</a><small>پایان: {{date(c.endsAtUtc)}}</small></div></article>}</div></section>}
    </main>`
})
export class DiscoverComponent {
  private readonly discovery = inject(DiscoveryService);
  private readonly seo = inject(SeoService);
  query = '';
  lastQuery = signal('');
  loading = signal(false);
  searched = signal(false);
  error = signal('');
  results = signal<Product[]>([]);
  recommendations = signal<Product[]>([]);
  campaigns = signal<Campaign[]>([]);
  constructor() {
    this.seo.set('کشف محصولات و پیشنهادهای هوشمند | روشن', 'جست‌وجوی هوشمند و پیشنهاد محصولات منتخب فروشگاه روشن.');
    this.discovery.recommendations().subscribe({ next: x => this.recommendations.set(x), error: () => this.error.set('دریافت پیشنهادها ممکن نشد.') });
    this.discovery.campaigns().subscribe({ next: x => this.campaigns.set(x), error: () => undefined });
  }
  quick(value: string) { this.query = value; this.search(); }
  search() {
    const q = this.query.trim(); if (q.length < 2) return;
    this.loading.set(true); this.error.set(''); this.lastQuery.set(q); this.searched.set(true);
    this.discovery.search(q).subscribe({ next: x => { this.results.set(x); this.loading.set(false); }, error: () => { this.loading.set(false); this.error.set('جست‌وجو انجام نشد. اتصال API را بررسی کن.'); } });
  }
  date(value: string) { return new Intl.DateTimeFormat('fa-IR', { dateStyle: 'medium' }).format(new Date(value)); }
}
