import { Component, DestroyRef, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { AuthService, AuthResponse } from '../core/auth.service';
import { Observable, timer } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { OrdersApiService, OrderDto } from '../core/orders-api.service';

@Component({
  standalone: true,
  imports: [RouterLink, CommonModule],
  template: `
    <div class="page-head"><div class="breadcrumbs"><a routerLink="/">خانه</a><span>/</span><span>حساب کاربری</span></div><span class="eyebrow">خانه‌ی روشن تو</span><h1>حساب کاربری</h1><p>سفارش‌ها و اطلاعات حساب خودت را مدیریت کن.</p></div>
    <main class="account-layout">
      @if(auth.isAuthenticated()){
        <section class="account-welcome">
          <span class="account-icon">ر</span><span class="eyebrow">خوش آمدی</span>
          <h2>{{auth.user()?.fullName}}</h2><p>{{auth.user()?.email}}</p>
          <button class="btn btn-light" type="button" (click)="logout()">خروج از حساب</button>
        </section>
        <section class="login-card">
          <h2>باشگاه مشتریان</h2><p>امتیاز فعلی: <b>{{loyalty()?.balance || 0}}</b></p><div class="order-history-item" *ngFor="let t of loyalty()?.transactions || []"><b>{{t.pointsDelta>0?'+':''}}{{t.pointsDelta}} امتیاز</b><small>{{t.description}} · {{date(t.createdAtUtc)}}</small></div>
          <div class="cx-grid">
            <article class="cx-card"><span class="eyebrow">کیف پول</span><strong>{{wallet()?.balance || 0 | number:'1.0-0'}} تومان</strong><small>اعتبار قابل استفاده</small><form (submit)="redeem($event)"><label>تبدیل امتیاز به کیف پول<input name="points" type="number" min="100" step="100" max="10000" required placeholder="مثلاً ۱۰۰"></label><button class="btn btn-light">تبدیل امتیاز</button></form></article>
            <article class="cx-card"><span class="eyebrow">سطح عضویت</span><strong>{{tier()?.tier || 'Bronze'}}</strong><small>خرید ۱۲ ماه اخیر: {{money(tier()?.annualSpend || 0)}}</small><div class="tier-progress"><span [style.width.%]="tier()?.progressPercent || 0"></span></div></article>
          </div>
          <article class="cx-card referral-card"><span class="eyebrow">دعوت دوستان</span><strong>{{referral()?.code || 'در حال دریافت…'}}</strong><p>کد دعوتت را با دوستانت به اشتراک بگذار. پاداش پس از احراز اولین سفارش واجد شرایط بررسی می‌شود.</p><button class="btn btn-light" type="button" (click)="copyReferral()">کپی کد دعوت</button><form (submit)="claimReferral($event)"><label>کد دعوت دوستان<input name="code" required placeholder="کد دعوت را وارد کن"></label><button class="btn btn-dark">ثبت کد دعوت</button></form></article>
          <div class="account-links"><a routerLink="/support">مرکز پشتیبانی و تیکت‌ها ←</a></div>
          <article class="cx-card notification-card"><span class="eyebrow">اعلان‌ها</span><h3>آخرین پیام‌ها <small>({{notifications()?.unreadCount || 0}} خوانده‌نشده)</small></h3>@for(n of notifications()?.items || [];track n.id){<div class="notification-row" [class.unread]="!n.isRead"><div><b>{{n.title}}</b><p>{{n.body}}</p><small>{{date(n.createdAtUtc)}}</small></div>@if(!n.isRead){<button class="btn btn-light" type="button" (click)="markNotification(n.id)">خواندم</button>}</div>} @empty {<p>اعلان تازه‌ای وجود ندارد.</p>}</article>
          <h2>سفارش‌های من</h2>
          @if(loading()){<p>در حال دریافت سفارش‌ها…</p>}
          @if(error()){<p role="alert">{{error()}}</p>}
          @for(order of orders();track order.id){
            <article class="order-history-item">
              <b>{{order.orderNumber}}</b><span>{{statusLabel(order.status)}}</span>
              <p>{{date(order.createdAtUtc)}} · {{money(order.total)}}</p>
              @if(order.trackingNumber){<p class="shipment-info">مرسوله: {{order.shippingProvider}} · کد رهگیری: <b>{{order.trackingNumber}}</b></p>}
              @if(order.status==='Delivered' && order.deliveredAtUtc){<small>تاریخ تحویل: {{date(order.deliveredAtUtc)}}</small>}
              @for(item of order.items;track item.productId){<small>{{item.productName}} × {{item.quantity}} · <a [routerLink]="['/product',item.productId]" [queryParams]="{reviewOrderId:order.id}">ثبت دیدگاه</a></small>}
              @if(order.status==='Delivered' || order.status==='Shipped'){<button class="btn btn-light" type="button" (click)="requestReturn(order.id)">درخواست مرجوعی</button>}
            </article>
          } @empty { @if(!loading()){<p>هنوز سفارشی ثبت نکرده‌ای.</p>} }
        </section>
      } @else {
        <section class="account-welcome"><span class="account-icon">ر</span><span class="eyebrow">خانه‌ی روشن تو</span><h2>همه‌چیز<br>یک‌جا، برای تو.</h2><p>با ایمیل و گذرواژه وارد شو یا حساب تازه‌ای بساز.</p><ul><li>پیگیری سفارش‌های قبلی</li><li>مشاهده وضعیت سفارش‌ها</li><li>مدیریت خریدها</li></ul></section>
        <section class="login-card">
          <div class="auth-tabs"><button type="button" [class.active]="mode()==='login'" (click)="mode.set('login')">ورود</button><button type="button" [class.active]="mode()==='register'" (click)="mode.set('register')">ثبت‌نام</button></div>
          @if(mode()==='login'){
            <form (submit)="login($event)"><h2>ورود به حساب</h2>
              <label>ایمیل<input name="email" type="email" required autocomplete="email" placeholder="name@example.com"></label>
              <label>گذرواژه<input name="password" type="password" required autocomplete="current-password"></label>
              <button class="btn btn-dark" [disabled]="busy()">ورود ←</button>
            </form>
          } @else {
            <form (submit)="register($event)"><h2>ساخت حساب روشن</h2>
              <label>نام و نام خانوادگی<input name="fullName" required minlength="2" autocomplete="name"></label>
              <label>ایمیل<input name="email" type="email" required autocomplete="email"></label>
              <label>گذرواژه (حداقل ۸ کاراکتر)<input name="password" type="password" required minlength="8" autocomplete="new-password"></label>
              <button class="btn btn-dark" [disabled]="busy()">ساخت حساب ←</button>
            </form>
          }
          @if(message()){<p role="status" class="auth-message">{{message()}}</p>}
        </section>
      }
    </main>`
})
export class AccountComponent {
  auth = inject(AuthService);
  private ordersApi = inject(OrdersApiService);
  private http = inject(HttpClient);
  private destroyRef = inject(DestroyRef);
  mode = signal<'login'|'register'>('login');
  busy = signal(false);
  message = signal('');
  loading = signal(false);
  error = signal('');
  orders = signal<OrderDto[]>([]);
  loyalty = signal<any>(null);
  wallet = signal<any>(null);
  tier = signal<any>(null);
  referral = signal<any>(null);
  notifications = signal<any>(null);
  constructor() { if (this.auth.isAuthenticated()) { this.loadOrders(); this.loadLoyalty(); this.loadExperience(); } timer(20000,20000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(()=>{ if(this.auth.isAuthenticated()) this.http.get<any>('/api/customer-experience/notifications').subscribe({next:x=>this.notifications.set(x)}); }); }
  loadExperience(): void {
    this.http.get<any>('/api/customer-experience/wallet').subscribe({next:x=>this.wallet.set(x),error:()=>this.wallet.set({balance:0,transactions:[]})});
    this.http.get<any>('/api/customer-experience/tier').subscribe({next:x=>this.tier.set(x)});
    this.http.get<any>('/api/customer-experience/referral').subscribe({next:x=>this.referral.set(x)});
    this.http.get<any>('/api/customer-experience/notifications').subscribe({next:x=>this.notifications.set(x)});
  }
  redeem(event: Event): void { event.preventDefault(); const form=event.target as HTMLFormElement; const points=Number(new FormData(form).get('points')); this.http.post<any>('/api/customer-experience/wallet/redeem-points',{points}).subscribe({next:x=>{this.message.set(x.message);form.reset();this.loadLoyalty();this.loadExperience();},error:e=>this.message.set(e?.error?.message||'تبدیل امتیاز انجام نشد.')}); }
  claimReferral(event: Event): void { event.preventDefault(); const form=event.target as HTMLFormElement; const code=String(new FormData(form).get('code')); this.http.post<any>('/api/customer-experience/referral/claim',{code}).subscribe({next:x=>{this.message.set(x.message);form.reset();this.loadExperience();},error:e=>this.message.set(e?.error?.message||'ثبت کد دعوت انجام نشد.')}); }
  markNotification(id:number): void { this.http.post(`/api/customer-experience/notifications/${id}/read`,{}).subscribe({next:()=>this.loadExperience()}); }
  copyReferral(): void { const code=this.referral()?.code; if(code) navigator.clipboard?.writeText(code).then(()=>this.message.set('کد دعوت کپی شد.')); }
  loadLoyalty(): void { this.http.get<any>('/api/account/loyalty').subscribe({next:x=>this.loyalty.set(x),error:()=>this.loyalty.set({balance:0,transactions:[]})}); }
  login(event: Event): void {
    event.preventDefault();
    const data = new FormData(event.target as HTMLFormElement);
    this.submitAuth(this.auth.login(String(data.get('email')), String(data.get('password'))), event.target as HTMLFormElement);
  }
  register(event: Event): void {
    event.preventDefault();
    const data = new FormData(event.target as HTMLFormElement);
    this.submitAuth(this.auth.register(String(data.get('fullName')), String(data.get('email')), String(data.get('password'))), event.target as HTMLFormElement);
  }
  private submitAuth(request: Observable<AuthResponse>, form: HTMLFormElement): void {
    this.busy.set(true); this.message.set('');
    request.subscribe({
      next: () => { this.busy.set(false); this.message.set('ورود با موفقیت انجام شد.'); form.reset(); this.loadOrders(); this.loadLoyalty(); this.loadExperience(); },
      error: (e: { error?: { message?: string } }) => { this.busy.set(false); this.message.set(e?.error?.message || 'ارتباط با سرور برقرار نشد یا اطلاعات ورود صحیح نیست.'); }
    });
  }
  loadOrders(): void {
    this.loading.set(true); this.error.set('');
    this.ordersApi.mine().subscribe({
      next: value => { this.orders.set(value); this.loading.set(false); },
      error: () => { this.error.set('دریافت سفارش‌ها ناموفق بود.'); this.loading.set(false); }
    });
  }
  requestReturn(orderId: number): void {
    const reason = prompt('لطفاً علت درخواست مرجوعی را بنویسید:');
    if (!reason?.trim()) return;
    this.http.post(`/api/orders/${orderId}/returns`, { reason }).subscribe({
      next: () => { this.message.set('درخواست مرجوعی ثبت شد و توسط پشتیبانی بررسی می‌شود.'); },
      error: (e: { error?: { message?: string } }) => { this.error.set(e?.error?.message || 'ثبت درخواست مرجوعی انجام نشد.'); }
    });
  }
  logout(): void { this.auth.logout(); this.orders.set([]); this.loyalty.set(null); this.wallet.set(null); this.tier.set(null); this.referral.set(null); this.notifications.set(null); this.message.set('از حساب خارج شدی.'); }
  statusLabel(s: string): string { return ({PendingPayment:'در انتظار پرداخت',Paid:'پرداخت‌شده',Processing:'در حال آماده‌سازی',Shipped:'ارسال‌شده',Delivered:'تحویل‌شده',Cancelled:'لغوشده'} as Record<string,string>)[s] || s; }
  money(n: number): string { return new Intl.NumberFormat('fa-IR').format(n)+' تومان'; }
  date(v: string): string { return new Intl.DateTimeFormat('fa-IR').format(new Date(v)); }
}
