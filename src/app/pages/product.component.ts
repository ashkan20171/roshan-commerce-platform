import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CartService } from '../core/cart.service';
import { SeoService } from '../core/seo.service';
import { CatalogApiService } from '../core/catalog-api.service';
import { CompareService } from '../core/compare.service';
import { Product } from '../data/products';
import { HttpClient } from '@angular/common/http';
import { AuthService } from '../core/auth.service';
import { FormsModule } from '@angular/forms';

@Component({
  standalone: true,
  imports: [RouterLink, FormsModule],
  template: `
    @if(loading()){<main class="empty-cart"><p>در حال دریافت اطلاعات محصول…</p></main>}
    @else if(product()){
      <div class="page-head"><div class="breadcrumbs"><a routerLink="/">خانه</a><span>/</span><a routerLink="/products">فروشگاه</a><span>/</span><span>{{product()!.name}}</span></div><span class="eyebrow">{{product()!.cat}}</span><h1>{{product()!.name}}</h1></div>
      <main class="detail-layout">
        <div class="detail-visual"><div class="product-art" [class]="'product-art photo-'+product()!.id" role="img" [attr.aria-label]="product()!.name"></div></div>
        <section class="detail-info"><span class="product-cat">{{product()!.cat}}</span><h2>{{product()!.name}}</h2><p>{{product()!.description}}</p>
          <div class="prices">@if(product()!.old){<del>{{money(product()!.old!)}}</del>}<strong>{{money(product()!.price)}}</strong></div>
          <p class="detail-tone">رنگ و حس: {{product()!.tone}}</p>
          @if(product()!.stockQuantity !== undefined){<p>{{product()!.stockQuantity! > 0 ? 'موجود در انبار' : 'ناموجود'}}</p>}
          <button class="btn btn-dark" (click)="add()" [disabled]="product()!.stockQuantity === 0">افزودن به سبد خرید ←</button>
          <section class="review-panel">
            <h3>دیدگاه خریداران</h3>
            @if(reviewSummary()){<p>میانگین امتیاز: <strong>{{reviewSummary().average}} از ۵</strong> · {{reviewSummary().count}} دیدگاه</p>}
            @for(r of reviews(); track r.id){<article class="review-item"><strong>{{r.title}}</strong><span>★ {{r.rating}} · {{r.author}}</span><p>{{r.body}}</p></article>}
            @if(auth.user()){
              <form class="review-form" (submit)="submitReview($event)"><h4>ثبت دیدگاه پس از خرید</h4>
                <label>شماره سفارش <input name="orderId" type="number" min="1" required [value]="reviewOrderId() || ''"></label>
                <label>امتیاز <select name="rating"><option value="5">۵ - عالی</option><option value="4">۴ - خوب</option><option value="3">۳ - متوسط</option><option value="2">۲ - ضعیف</option><option value="1">۱ - خیلی ضعیف</option></select></label>
                <label>عنوان <input name="title" maxlength="120" required></label><label>متن دیدگاه <textarea name="body" maxlength="2000" required></textarea></label>
                <button class="btn btn-dark" [disabled]="reviewBusy()">{{reviewBusy()?'در حال ارسال…':'ارسال برای بررسی'}}</button><p aria-live="polite">{{reviewMessage()}}</p>
              </form>
            } @else {<p><a routerLink="/account">برای ثبت دیدگاه وارد حساب کاربری شوید.</a></p>}
          </section>
          <ul><li>ارسال به سراسر ایران</li><li>۷ روز فرصت بازگشت طبق سیاست فروشگاه</li><li>بسته‌بندی امن و دوست‌داشتنی</li></ul>
        </section>
      </main>
    } @else {<main class="empty-cart"><h2>محصول پیدا نشد</h2><a class="btn btn-dark" routerLink="/products">بازگشت به فروشگاه</a></main>}`
})
export class ProductComponent {
  private route = inject(ActivatedRoute);
  private cart = inject(CartService);
  private seo = inject(SeoService);
  private catalog = inject(CatalogApiService);
  private compare = inject(CompareService);
  private http = inject(HttpClient);
  auth = inject(AuthService);
  reviewOrderId = signal<number | null>(null);
  reviews = signal<any[]>([]); reviewSummary = signal<any>(null); reviewMessage = signal(''); reviewBusy = signal(false);
  product = signal<Product | null>(null);
  loading = signal(true);
  constructor() {
    this.route.queryParamMap.subscribe(params => this.reviewOrderId.set(Number(params.get('reviewOrderId')) || null));
    this.route.paramMap.subscribe(params => {
      const id = Number(params.get('id'));
      if (!Number.isInteger(id) || id < 1) { this.loading.set(false); return; }
      this.loading.set(true);
      this.catalog.getProduct(id).subscribe({
        next: p => { this.product.set(p); this.compare.registerProducts([p]); this.loading.set(false); this.seo.setProduct(`${p.name} | فروشگاه روشن`, p.description, p); this.loadReviews(p.id); },
        error: () => { this.product.set(null); this.loading.set(false); this.seo.set('محصول پیدا نشد | روشن','محصول مورد نظر در فروشگاه روشن یافت نشد.'); }
      });
    });
  }
  loadReviews(id:number){this.http.get<any>(`/api/products/${id}/reviews`).subscribe({next:x=>{this.reviewSummary.set(x);this.reviews.set(x.reviews||[])},error:()=>{this.reviewSummary.set({average:0,count:0});this.reviews.set([])}})}
  submitReview(event:Event){event.preventDefault();const p=this.product();if(!p)return;const form=event.target as HTMLFormElement;const data=new FormData(form);this.reviewBusy.set(true);this.http.post(`/api/products/${p.id}/reviews`,{orderId:Number(data.get('orderId')),rating:Number(data.get('rating')),title:String(data.get('title')),body:String(data.get('body'))}).subscribe({next:(x:any)=>{this.reviewMessage.set(x.message);this.reviewBusy.set(false);form.reset()},error:e=>{this.reviewMessage.set(e?.error?.message||'ثبت دیدگاه انجام نشد.');this.reviewBusy.set(false)}})}
  add(): void { const p = this.product(); if (p) this.cart.add(p); }
  money(n: number): string { return new Intl.NumberFormat('fa-IR').format(n) + ' تومان'; }
}
