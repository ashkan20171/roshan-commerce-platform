import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CompareService } from '../core/compare.service';
import { SeoService } from '../core/seo.service';
import { CatalogApiService } from '../core/catalog-api.service';

@Component({
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="page-head">
      <div class="breadcrumbs"><a routerLink="/">خانه</a><span>/</span><span>مقایسه محصولات</span></div>
      <span class="eyebrow">انتخاب آگاهانه‌تر</span>
      <h1>مقایسه محصولات</h1>
      <p>ویژگی‌ها را کنار هم ببین و با خیال راحت‌تر انتخاب کن.</p>
    </div>
    <main class="compare-page">
      @if (compare.products().length < 2) {
        <section class="compare-empty">
          <span aria-hidden="true">⇄</span>
          <h2>برای مقایسه، دست‌کم دو محصول انتخاب کن</h2>
          <p>از صفحه فروشگاه، محصولات دلخواهت را به فهرست مقایسه اضافه کن. حداکثر سه محصول قابل مقایسه است.</p>
          <a class="btn btn-dark" routerLink="/products">رفتن به فروشگاه ←</a>
        </section>
      } @else {
        <div class="compare-heading"><p>{{compare.count()}} محصول انتخاب شده</p><button class="text-link" type="button" (click)="compare.clear()">پاک کردن مقایسه</button></div>
        <div class="compare-table-wrap" role="region" aria-label="جدول مقایسه محصولات" tabindex="0">
          <table class="compare-table">
            <thead><tr><th scope="col">مشخصات</th>@for (product of compare.products(); track product.id) {<th scope="col"><button class="compare-remove" type="button" (click)="compare.remove(product.id)" [attr.aria-label]="'حذف '+product.name+' از مقایسه">×</button><span class="compare-product-name">{{product.name}}</span><a [routerLink]="['/product', product.id]">مشاهده محصول</a></th>}</tr></thead>
            <tbody>
              <tr><th scope="row">دسته‌بندی</th>@for (product of compare.products(); track product.id) {<td>{{product.cat}}</td>}</tr>
              <tr><th scope="row">قیمت</th>@for (product of compare.products(); track product.id) {<td class="compare-price">{{money(product.price)}}</td>}</tr>
              <tr><th scope="row">قیمت قبلی</th>@for (product of compare.products(); track product.id) {<td>{{product.old ? money(product.old) : '—'}}</td>}</tr>
              <tr><th scope="row">رنگ و حس</th>@for (product of compare.products(); track product.id) {<td>{{product.tone}}</td>}</tr>
              <tr><th scope="row">درباره محصول</th>@for (product of compare.products(); track product.id) {<td>{{product.description}}</td>}</tr>
              <tr><th scope="row">عملیات</th>@for (product of compare.products(); track product.id) {<td><a class="btn btn-dark compare-buy" [routerLink]="['/product', product.id]">جزئیات و خرید</a></td>}</tr>
            </tbody>
          </table>
        </div>
        <p class="compare-hint">برای افزودن محصول دیگر، به فروشگاه برگرد. حداکثر سه محصول هم‌زمان مقایسه می‌شوند.</p>
      }
    </main>
  `
})
export class CompareComponent {
  readonly compare = inject(CompareService);
  private catalog = inject(CatalogApiService);
  constructor() {
    inject(SeoService).set('مقایسه محصولات | فروشگاه روشن', 'مقایسه قیمت، دسته‌بندی و مشخصات محصولات فروشگاه روشن در یک نگاه.');
    this.catalog.getProducts({ page: 1, pageSize: 100 }).subscribe({
      next: products => this.compare.registerProducts(products),
      error: () => { /* Keep cached products visible if the API is temporarily unavailable. */ }
    });
  }
  money(value: number): string { return new Intl.NumberFormat('fa-IR').format(value) + ' تومان'; }
}
