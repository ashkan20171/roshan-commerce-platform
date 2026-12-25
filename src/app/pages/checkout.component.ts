import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CartService } from '../core/cart.service';
import { AuthService } from '../core/auth.service';
import { OrdersApiService } from '../core/orders-api.service';
import { HttpClient } from '@angular/common/http';
import { OnInit } from '@angular/core';

@Component({
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="page-head"><div class="breadcrumbs"><a routerLink="/">خانه</a><span>/</span><a routerLink="/cart">سبد خرید</a><span>/</span><span>تکمیل سفارش</span></div><span class="eyebrow">تقریباً رسیدیم</span><h1>تکمیل سفارش</h1><p>اطلاعات تحویل را وارد کن تا سفارش در سیستم ثبت شود.</p></div>
    @if(!auth.isAuthenticated()){
      <main class="empty-cart"><h2>برای ثبت سفارش ابتدا وارد حساب شو.</h2><a class="btn btn-dark" routerLink="/account">ورود یا ثبت‌نام ←</a></main>
    } @else if(!cart.lines().length){
      <main class="empty-cart"><h2>سبد خرید خالی است.</h2><a class="btn btn-dark" routerLink="/products">رفتن به فروشگاه ←</a></main>
    } @else {
      <main class="checkout-layout">
        <form class="checkout-form" (submit)="placeOrder($event)">
          <section><h2><span>۱</span> اطلاعات تماس</h2>
            <div class="field-row"><label>نام تحویل‌گیرنده<input name="recipientName" required minlength="2" [value]="auth.user()?.fullName"></label><label>شماره موبایل<input name="phoneNumber" required type="tel" placeholder="09121234567"></label></div>
          </section>
          <section><h2><span>۲</span> نشانی تحویل</h2>
            <label>نشانی کامل<input name="shippingAddress" required minlength="10" placeholder="استان، شهر، خیابان، کوچه، پلاک و واحد"></label>
          </section>
          <section><h2><span>۳</span> کد تخفیف و پرداخت</h2><label>کد تخفیف (در صورت داشتن)<input name="couponCode" placeholder="مثلاً ROSHAN10" autocomplete="off"></label><p>در این نسخه سفارش با وضعیت «در انتظار پرداخت» ثبت می‌شود؛ درگاه بانکی هنوز متصل نشده است.</p></section>
          <button class="btn btn-dark submit-order" [disabled]="busy()">ثبت سفارش ←</button>
          @if(message()){<p role="status">{{message()}}</p>}
        </form>
        <aside class="order-summary checkout-summary"><h2>سفارش تو</h2>
          @for(line of cart.lines();track line.product.id){<div><span>{{line.product.name}} × {{line.quantity}}</span><b>{{money(line.product.price*line.quantity)}}</b></div>}
          <hr><div class="summary-total"><span>جمع محصولات</span><b>{{money(cart.total())}}</b></div><div><span>هزینه ارسال برآوردی</span><b>{{shipping()?.fee===0?'رایگان':money(shipping()?.fee||0)}}</b></div><small>{{shipping()?.message||'هزینه ارسال در حال محاسبه است.'}}</small>
        </aside>
      </main>
    }`
})
export class CheckoutComponent implements OnInit {
  cart = inject(CartService);
  auth = inject(AuthService);
  private orders = inject(OrdersApiService);
  private router = inject(Router);
  private http = inject(HttpClient);
  shipping = signal<any>(null);
  busy = signal(false);
  ngOnInit(){this.http.post<any>('/api/shipping/quote',{subtotal:this.cart.total()}).subscribe({next:x=>this.shipping.set(x),error:()=>this.shipping.set(null)});}
  message = signal('');
  placeOrder(event: Event): void {
    event.preventDefault();
    const form = event.target as HTMLFormElement;
    const data = new FormData(form);
    const payload = {
      recipientName: String(data.get('recipientName') || ''),
      phoneNumber: String(data.get('phoneNumber') || ''),
      shippingAddress: String(data.get('shippingAddress') || ''),
      items: this.cart.lines().map(line => ({ productId: line.product.id, quantity: line.quantity })),
      couponCode: String(data.get('couponCode') || '').trim() || null
    };
    this.busy.set(true); this.message.set('');
    this.orders.create(payload).subscribe({
      next: order => {
        this.cart.clear(); this.busy.set(false);
        this.router.navigate(['/account'], { queryParams: { order: order.orderNumber } });
      },
      error: e => {
        this.busy.set(false);
        this.message.set(e?.error?.message || 'ثبت سفارش انجام نشد. موجودی یا ارتباط سرور را بررسی کن.');
      }
    });
  }
  money(n: number): string { return new Intl.NumberFormat('fa-IR').format(n)+' تومان'; }
}
