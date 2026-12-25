import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { EngagementService } from '../core/engagement.service';
import { ProductCardComponent } from '../shared/product-card.component';
import { Product } from '../data/products';

type ChatMessage = { role: 'user' | 'assistant'; text: string; products?: Product[]; engine?: string; isGenerativeAi?: boolean };
@Component({
  standalone: true, imports: [FormsModule, RouterLink, ProductCardComponent],
  template: `
  <main class="assistant-page" dir="rtl">
    <section class="assistant-hero"><span class="eyebrow">همراه انتخاب در روشن</span><h1>برای انتخاب بهتر، با هم فکر کنیم.</h1><p>نیازت را ساده توضیح بده؛ مثلاً دنبال هدیه‌ای تا یک میلیون تومان هستی یا رایحه‌ای ملایم برای خانه.</p><div class="assistant-note">در صورت تنظیم سرویس هوش مصنوعی، پاسخ با تکیه بر کاتالوگ محصولات تولید می‌شود؛ در غیر این صورت موتور پیشنهاد کاتالوگ فعال است. متن درخواست و اطلاعات عمومی محصولات ممکن است برای پردازش به ارائه‌دهنده AI ارسال شود؛ اطلاعات حساب و سفارش ارسال نمی‌شود.</div></section>
    <section class="assistant-chat" aria-label="گفت‌وگو با دستیار خرید">
      <div class="assistant-messages" aria-live="polite">@for(message of messages(); track $index){<article class="chat-message" [class.from-user]="message.role === 'user'"><span>{{message.role === 'user' ? 'شما' : 'دستیار روشن'}}</span>@if(message.role === 'assistant' && message.engine){<small class="engine-label">{{message.isGenerativeAi ? 'پاسخ با هوش مصنوعی' : 'پیشنهاد بر اساس کاتالوگ'}}</small>}<p>{{message.text}}</p>@if(message.products?.length){<div class="product-grid">@for(product of message.products;track product.id){<app-product-card [product]="product"/>}</div>}</article>}</div>
      @if(error()){<p class="api-error" role="alert">{{error()}}</p>}
      <form class="assistant-form" (ngSubmit)="send()"><label class="sr-only" for="assistant-prompt">نیاز خود را بنویسید</label><textarea id="assistant-prompt" name="prompt" [(ngModel)]="prompt" maxlength="500" required placeholder="مثلاً برای یک دوست، هدیه‌ای کاربردی تا ۸۰۰ هزار تومان می‌خواهم…"></textarea><button class="btn" [disabled]="loading() || prompt.trim().length < 3">{{loading() ? 'در حال بررسی…' : 'پیشنهاد بده'}}</button></form>
      <div class="assistant-suggestions"><button type="button" (click)="quick('برای خانه رایحه‌ای ملایم و آرامش‌بخش می‌خواهم')">رایحه برای خانه</button><button type="button" (click)="quick('برای هدیه تا ۱ میلیون تومان چه پیشنهادی داری؟')">هدیه با بودجه مشخص</button><button type="button" (click)="quick('محصولات مراقبت پوست موجود را پیشنهاد بده')">مراقبت از پوست</button></div>
    </section>
    <p class="assistant-footnote">قیمت و موجودی ممکن است تغییر کند؛ اطلاعات نهایی را در صفحه محصول و هنگام ثبت سفارش بررسی کن. <a routerLink="/products">مشاهده همه محصولات</a></p>
  </main>`,
  styles: [`
    .assistant-page{max-width:1120px;margin:0 auto;padding:56px 24px 80px;color:#27372f}.assistant-hero{max-width:760px;margin:0 auto 28px;text-align:center}.assistant-hero h1{font-size:clamp(2rem,5vw,3.5rem);line-height:1.35;margin:12px 0}.assistant-hero p{color:#68776e;line-height:2}.assistant-note{display:inline-block;background:#f3f5ef;color:#657266;padding:10px 16px;border-radius:12px;font-size:.85rem}.assistant-chat{background:#fff;border:1px solid #e8ece5;border-radius:24px;padding:22px;box-shadow:0 18px 60px #263b2b0d}.assistant-messages{display:grid;gap:14px;max-height:620px;overflow:auto;padding:4px}.chat-message{max-width:88%;background:#f4f6f1;border-radius:18px;padding:14px 18px;justify-self:start}.chat-message.from-user{background:#e8f1e8;justify-self:end}.chat-message span{font-size:.75rem;color:#718075;font-weight:700}.engine-label{display:inline-block;margin-right:8px;color:#527a5d;font-size:.7rem}.chat-message p{line-height:1.9;margin:6px 0}.chat-message .product-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(190px,1fr));gap:12px;margin-top:12px}.assistant-form{display:flex;gap:12px;align-items:end;border-top:1px solid #edf0ea;margin-top:18px;padding-top:18px}.assistant-form textarea{flex:1;min-height:78px;resize:vertical;border:1px solid #dfe6dc;border-radius:14px;padding:14px;font:inherit}.assistant-suggestions{display:flex;gap:8px;flex-wrap:wrap;margin-top:12px}.assistant-suggestions button{border:1px solid #e1e8df;border-radius:99px;background:#fff;padding:8px 13px;color:#536558;cursor:pointer}.assistant-footnote{text-align:center;color:#718075;font-size:.85rem;margin-top:20px}.assistant-footnote a{color:#527a5d;font-weight:700}@media(max-width:640px){.assistant-page{padding:32px 14px 56px}.assistant-chat{padding:14px}.assistant-form{flex-direction:column;align-items:stretch}.assistant-form .btn{width:100%}.chat-message{max-width:100%}}
  `]
})
export class AssistantComponent {
  private readonly engagement = inject(EngagementService);
  prompt = ''; loading = signal(false); error = signal('');
  messages = signal<ChatMessage[]>([{ role: 'assistant', text: 'سلام! من دستیار انتخاب روشن هستم. بگو دنبال چه محصولی هستی، برای چه کاربردی می‌خواهی و حدود بودجه‌ات چقدر است.' }]);
  quick(value: string) { this.prompt = value; this.send(); }
  send() { const message = this.prompt.trim(); if (message.length < 3 || this.loading()) return; this.messages.update(items => [...items, { role: 'user', text: message }]); this.prompt = ''; this.loading.set(true); this.error.set(''); this.engagement.recommend(message).subscribe({ next: result => { this.messages.update(items => [...items, { role: 'assistant', text: result.answer, products: result.products, engine: result.engine, isGenerativeAi: result.isGenerativeAi }]); this.loading.set(false); }, error: () => { this.error.set('دریافت پیشنهاد ممکن نشد. اتصال API را بررسی کن.'); this.loading.set(false); } }); }
}
