import { Component, DestroyRef, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { timer } from 'rxjs';
import { AuthService } from '../core/auth.service';

type TicketMessage = { id: number; senderRole: string; body: string; createdAtUtc: string };
type Ticket = { id: number; subject: string; category: string; priority: string; status: string; createdAtUtc: string; messages: TicketMessage[] };
@Component({ standalone: true, imports: [CommonModule, RouterLink], template: `
<section class="page-head"><div class="breadcrumbs"><a routerLink="/">خانه</a><span>/</span><span>پشتیبانی</span></div><span class="eyebrow">همراه روشن</span><h1>مرکز پشتیبانی</h1><p>سؤالت را مطرح کن؛ همکاران ما پیگیری می‌کنند.</p></section>
<main class="support-page">
 @if(!auth.isAuthenticated()){<section class="support-empty"><h2>برای استفاده از پشتیبانی وارد حساب شو</h2><a class="btn btn-dark" routerLink="/account">ورود به حساب</a></section>}
 @else {
  <p class="support-ai-link"><a routerLink="/assistant-chat">گفت‌وگو با دستیار هوشمند پشتیبانی ←</a></p><section class="support-compose"><div><span class="eyebrow">درخواست تازه</span><h2>چطور می‌توانیم کمک کنیم؟</h2><p>موضوع و پیام خودت را بنویس تا یک تیکت پشتیبانی ایجاد شود.</p></div>
   <form (submit)="create($event)"><label>موضوع<input name="subject" required maxlength="140" placeholder="مثلاً پیگیری سفارش"></label><label>دسته‌بندی<select name="category"><option value="General">عمومی</option><option value="Order">سفارش</option><option value="Payment">پرداخت</option><option value="Product">محصول</option><option value="Other">سایر</option></select></label><label>پیام<textarea name="message" required maxlength="3000" rows="4" placeholder="جزئیات درخواستت را بنویس..."></textarea></label><button class="btn btn-dark" [disabled]="busy()">{{busy()?'در حال ارسال…':'ثبت درخواست پشتیبانی'}}</button></form>
  </section>
  @if(message()){<p class="support-feedback" role="status">{{message()}}</p>}
  <section class="support-list"><div class="support-list-head"><div><span class="eyebrow">پیگیری درخواست‌ها</span><h2>تیکت‌های من</h2></div><button class="btn btn-light" type="button" (click)="load()">به‌روزرسانی</button></div>
   @for(ticket of tickets();track ticket.id){<article class="support-ticket"><header><div><b>#{{ticket.id}} · {{ticket.subject}}</b><small>{{date(ticket.createdAtUtc)}} · {{status(ticket.status)}}</small></div><span class="ticket-status">{{status(ticket.status)}}</span></header><div class="ticket-messages">@for(m of ticket.messages;track m.id){<div class="ticket-message" [class.from-admin]="m.senderRole==='Admin'"><small>{{m.senderRole==='Admin'?'پشتیبانی روشن':'شما'}} · {{date(m.createdAtUtc)}}</small><p>{{m.body}}</p></div>}</div>
    @if(ticket.status!=='Closed'){<form class="ticket-reply" (submit)="reply($event,ticket.id)"><label class="sr-only" [attr.for]="'reply-'+ticket.id">پاسخ</label><input [id]="'reply-'+ticket.id" name="message" required maxlength="3000" placeholder="پاسخ شما..."><button class="btn btn-dark">ارسال</button></form>}
   </article>} @empty {<div class="support-empty"><p>هنوز تیکتی ثبت نکرده‌ای.</p></div>}
  </section>
 }
</main>` })
export class SupportComponent {
 auth=inject(AuthService); private http=inject(HttpClient); private destroyRef=inject(DestroyRef);
 tickets=signal<Ticket[]>([]); busy=signal(false); message=signal('');
 constructor(){if(this.auth.isAuthenticated()){this.load();timer(20000,20000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(()=>this.load());}}
 load(){this.http.get<Ticket[]>('/api/customer-experience/tickets').subscribe({next:x=>this.tickets.set(x),error:()=>this.message.set('دریافت تیکت‌ها ناموفق بود.')});}
 create(event:Event){event.preventDefault();const form=event.target as HTMLFormElement;const data=new FormData(form);this.busy.set(true);this.http.post('/api/customer-experience/tickets',{subject:data.get('subject'),category:data.get('category'),message:data.get('message')}).subscribe({next:()=>{this.busy.set(false);this.message.set('درخواست پشتیبانی ثبت شد.');form.reset();this.load();},error:()=>{this.busy.set(false);this.message.set('ثبت درخواست انجام نشد. دوباره تلاش کن.');}});}
 reply(event:Event,id:number){event.preventDefault();const form=event.target as HTMLFormElement;const data=new FormData(form);this.http.post(`/api/customer-experience/tickets/${id}/messages`,{message:data.get('message')}).subscribe({next:()=>{form.reset();this.load();},error:()=>this.message.set('ارسال پاسخ انجام نشد.')});}
 status(s:string){return ({Open:'باز',InProgress:'در حال بررسی',WaitingForCustomer:'منتظر پاسخ شما',Closed:'بسته'} as Record<string,string>)[s]||s;}
 date(value:string){return new Intl.DateTimeFormat('fa-IR',{dateStyle:'medium',timeStyle:'short'}).format(new Date(value));}
}
