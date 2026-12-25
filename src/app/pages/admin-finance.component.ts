import { CommonModule } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { RouterLink } from '@angular/router';

@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
  <main class="finance-page" dir="rtl">
    <header><div><span class="eyebrow">FINANCIAL CONTROL CENTER · PHASE 21</span><h1>مرکز عملیات مالی</h1><p>بازپرداخت مشتریان، تطبیق صورتحساب و وضعیت تسویه فروشندگان</p></div><a routerLink="/admin">بازگشت به مدیریت</a></header>
    @if (message()) { <p class="notice" role="status">{{message()}}</p> }
    @if (error()) { <p class="error" role="alert">{{error()}}</p> }
    <section class="metrics">
      <article><span>تلاش پرداخت موفق</span><strong>{{summary()?.successfulPaymentAttempts ?? 0}}</strong></article>
      <article><span>درگاه پیکربندی‌نشده</span><strong>{{summary()?.unconfiguredPaymentAttempts ?? 0}}</strong></article>
      <article><span>درخواست بازپرداخت</span><strong>{{count(summary()?.refunds)}}</strong></article>
      <article><span>ردیف‌های تطبیق‌نیافته</span><strong>{{countStatus(summary()?.reconciliations,'Unmatched')}}</strong></article>
    </section>
    <section class="panel"><div class="section-head"><div><h2>درخواست‌های بازپرداخت</h2><p>تأیید درخواست به معنی انتقال وجه نیست.</p></div><button (click)="load()">به‌روزرسانی</button></div>
      @for (r of refunds(); track r.id) { <article class="row"><div><b>سفارش {{r.orderNumber}} · {{r.customerName}}</b><small>{{money(r.amount)}} {{r.currency}} · {{r.reason}}</small><span class="state">{{status(r.status)}}</span>@if(r.adminNote){<small>یادداشت: {{r.adminNote}}</small>}@if(r.providerRefundReference){<small>مرجع بازپرداخت: {{r.providerRefundReference}}</small>}</div>
        @if(r.status==='Requested'||r.status==='NeedMoreInfo'){<div class="actions"><input #note placeholder="یادداشت مدیر (اختیاری)"><button (click)="review(r.id,'Approved',note.value)">تأیید</button><button class="muted" (click)="review(r.id,'NeedMoreInfo',note.value)">اطلاعات بیشتر</button><button class="danger" (click)="review(r.id,'Rejected',note.value)">رد</button></div>}
        @if(r.status==='Approved'){<div class="actions"><input #reference placeholder="مرجع واقعی بازپرداخت" dir="ltr"><button (click)="markRefunded(r.id,reference.value)">ثبت بازپرداخت انجام‌شده</button></div>}
      </article> } @empty { <p class="empty">درخواست بازپرداختی وجود ندارد.</p> }
    </section>
    <section class="panel"><div class="section-head"><div><h2>ثبت ردیف صورتحساب</h2><p>ورود دستی اطلاعات صورتحساب بانکی یا درگاه؛ اتصال مستقیم بانکی فعال نیست.</p></div></div>
      <form class="statement-form" (ngSubmit)="addStatement()">
        <label>ارائه‌دهنده<input name="provider" [(ngModel)]="statement.provider" required maxlength="80" placeholder="نام درگاه یا بانک"></label>
        <label>شماره صورتحساب<input name="statementReference" [(ngModel)]="statement.statementReference" required maxlength="120"></label>
        <label>شماره تراکنش<input name="transactionReference" [(ngModel)]="statement.transactionReference" required maxlength="160" dir="ltr"></label>
        <label>نوع تراکنش<select name="direction" [(ngModel)]="statement.direction"><option value="Incoming">واریز</option><option value="Outgoing">برداشت</option></select></label>
        <label>مبلغ<input name="amount" [(ngModel)]="statement.amount" type="number" min="0.01" step="0.01" required></label>
        <label>ارز<input name="currency" [(ngModel)]="statement.currency" required maxlength="3" dir="ltr"></label>
        <label class="wide">یادداشت<input name="note" [(ngModel)]="statement.note" maxlength="500"></label>
        <button type="submit" [disabled]="saving()">{{saving()?'در حال ثبت…':'ثبت و تطبیق'}}</button>
      </form>
    </section>
    <section class="panel"><h2>سوابق تطبیق مالی</h2>
      @for (x of reconciliation(); track x.id) { <article class="row compact"><div><b>{{x.provider}} · {{x.transactionReference}}</b><small>صورتحساب {{x.statementReference}} · {{x.direction==='Incoming'?'واریز':'برداشت'}} · {{money(x.amount)}} {{x.currency}}</small></div><span class="state" [class.good]="x.status==='Matched'">{{status(x.status)}}</span></article> } @empty { <p class="empty">هنوز ردیفی ثبت نشده است.</p> }
    </section>
    <p class="disclaimer">این صفحه ابزار ثبت و کنترل است، نه درگاه پرداخت یا بانکداری خودکار. فقط پس از تأیید واقعی ارائه‌دهنده، مرجع پرداخت یا بازپرداخت را ثبت کنید.</p>
  </main>`,
  styles: [`
  .finance-page{max-width:1180px;margin:0 auto 90px;padding:38px 5vw;color:#243b32}.finance-page header,.section-head{display:flex;justify-content:space-between;align-items:center;gap:20px}.finance-page h1{font-size:clamp(28px,4vw,42px);margin:8px 0}.finance-page h2{font-size:20px;margin:0 0 6px}.finance-page p{color:#718078;margin:5px 0 15px}.eyebrow{font-size:11px;letter-spacing:1.6px;color:#8b7654}.finance-page a{color:#426d58;text-decoration:none}.metrics{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin:26px 0}.metrics article,.panel{background:#fff;border:1px solid #e6ebe7;border-radius:18px;padding:20px;box-shadow:0 8px 24px #263b3010}.metrics span,.row small{display:block;color:#77857d;font-size:13px}.metrics strong{display:block;font-size:28px;margin-top:8px}.panel{margin:16px 0}.row{display:flex;justify-content:space-between;align-items:center;gap:20px;padding:16px 0;border-top:1px solid #edf0ed}.row:first-of-type{margin-top:12px}.row b{display:block}.row small{margin-top:6px;max-width:680px}.state{display:inline-block;background:#f1eee5;color:#7a6948;border-radius:30px;padding:5px 10px;font-size:12px;margin-top:8px}.state.good{background:#e5f3e9;color:#287044}.actions{display:flex;flex-wrap:wrap;gap:7px;align-items:center;max-width:420px}.finance-page input,.finance-page select{min-width:120px;border:1px solid #dce4de;border-radius:9px;padding:9px;background:#fff;color:#243b32}.finance-page button{border:0;border-radius:9px;background:#315e49;color:white;padding:10px 14px;cursor:pointer}.finance-page button.muted{background:#e8eee9;color:#315e49}.finance-page button.danger{background:#f8e9e7;color:#9b4036}.finance-page button:disabled{opacity:.6;cursor:wait}.statement-form{display:grid;grid-template-columns:repeat(3,1fr);gap:14px;margin-top:16px}.statement-form label{display:grid;gap:6px;font-size:13px;color:#64736a}.statement-form .wide{grid-column:span 2}.statement-form button{align-self:end}.notice,.error{padding:12px 16px;border-radius:10px;background:#e6f4e9;color:#28633b}.error{background:#fae9e7;color:#9b4036}.empty{padding:14px 0}.disclaimer{font-size:12px;text-align:center;margin:22px 0}.compact{padding:12px 0}@media(max-width:760px){.metrics{grid-template-columns:repeat(2,1fr)}.statement-form{grid-template-columns:1fr 1fr}.row,.finance-page header{align-items:flex-start;flex-direction:column}.actions{max-width:none}.statement-form .wide{grid-column:span 2}}@media(max-width:460px){.statement-form{grid-template-columns:1fr}.statement-form .wide{grid-column:auto}}
  `]
})
export class AdminFinanceComponent implements OnInit {
  private http = inject(HttpClient);
  summary = signal<any>(null); refunds = signal<any[]>([]); reconciliation = signal<any[]>([]);
  message = signal(''); error = signal(''); saving = signal(false);
  statement = { provider: '', statementReference: '', transactionReference: '', direction: 'Incoming', amount: 0, currency: 'IRR', note: '' };
  ngOnInit() { this.load(); }
  load() {
    this.http.get<any>('/api/admin/finance-operations/summary').subscribe({ next: x => this.summary.set(x), error: e => this.fail(e) });
    this.http.get<any[]>('/api/admin/finance-operations/refunds').subscribe({ next: x => this.refunds.set(x), error: e => this.fail(e) });
    this.http.get<any[]>('/api/admin/finance-operations/reconciliation').subscribe({ next: x => this.reconciliation.set(x), error: e => this.fail(e) });
  }
  review(id: number, status: string, note: string) {
    this.http.put(`/api/admin/finance-operations/refunds/${id}/review`, { status, note }).subscribe({ next: () => { this.notify('وضعیت درخواست بازپرداخت به‌روزرسانی شد.'); this.load(); }, error: e => this.fail(e) });
  }
  markRefunded(id: number, providerRefundReference: string) {
    if (!providerRefundReference.trim()) { this.error.set('مرجع واقعی بازپرداخت الزامی است.'); return; }
    this.http.post(`/api/admin/finance-operations/refunds/${id}/mark-refunded`, { providerRefundReference }).subscribe({ next: () => { this.notify('مرجع بازپرداخت ثبت شد.'); this.load(); }, error: e => this.fail(e) });
  }
  addStatement() {
    this.saving.set(true);
    this.http.post('/api/admin/finance-operations/reconciliation', this.statement).subscribe({ next: () => { this.saving.set(false); this.statement = { provider: '', statementReference: '', transactionReference: '', direction: 'Incoming', amount: 0, currency: 'IRR', note: '' }; this.notify('ردیف صورتحساب ثبت شد.'); this.load(); }, error: e => { this.saving.set(false); this.fail(e); } });
  }
  count(rows: any[] | undefined) { return rows?.reduce((sum, x) => sum + x.count, 0) ?? 0; }
  countStatus(rows: any[] | undefined, status: string) { return rows?.find(x => x.status === status)?.count ?? 0; }
  money(value: number) { return new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 2 }).format(value ?? 0); }
  status(value: string) { return ({ Requested: 'درخواست‌شده', Approved: 'تأییدشده', Rejected: 'ردشده', NeedMoreInfo: 'نیازمند اطلاعات', Refunded: 'بازپرداخت‌شده', Matched: 'تطبیق‌شده', Unmatched: 'تطبیق‌نیافته', Exception: 'مغایرت' } as Record<string, string>)[value] ?? value; }
  private notify(value: string) { this.message.set(value); this.error.set(''); }
  private fail(error: any) { this.error.set(error?.error?.message ?? 'ارتباط با سرویس مالی برقرار نشد. دسترسی مدیر و اجرای API را بررسی کنید.'); this.message.set(''); }
}
