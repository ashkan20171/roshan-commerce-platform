import { Component, inject, signal, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { AuthService } from '../core/auth.service';
import { RealtimeService, LiveAssistantMessage, LiveCustomerNotification } from '../core/realtime.service';

type Conversation = { id: string; title: string; updatedAtUtc: string; messageCount: number };
type ChatMessage = { id?: number; role: 'user' | 'assistant'; content: string; engine?: string };
@Component({ standalone: true, imports: [CommonModule, FormsModule, RouterLink], template: `
<main class="ai-chat-page" dir="rtl">
 <header class="ai-chat-head"><span class="eyebrow">دستیار پشتیبانی روشن</span><h1>همراه هوشمند خرید و پشتیبانی</h1><p>می‌توانی درباره راهنمای فروشگاه و سفارش‌های خودت سؤال کنی. دستیار فقط اطلاعات را توضیح می‌دهد و امکان انجام عملیات مالی یا تغییر سفارش را ندارد.</p></header>
 @if(!auth.isAuthenticated()){<section class="ai-login"><h2>برای ذخیره تاریخچه و مشاهده اطلاعات سفارش‌ها وارد حساب شو</h2><a class="btn btn-dark" routerLink="/account">ورود به حساب کاربری</a></section>} @else {
 <div class="ai-chat-layout">
  <aside class="ai-conversations"><button class="btn btn-dark" type="button" (click)="create()" [disabled]="busy()">+ گفت‌وگوی جدید</button><h2>گفت‌وگوهای قبلی</h2>
   @for(item of conversations();track item.id){<div class="conversation-entry"><button class="conversation-item" [class.active]="activeId()===item.id" (click)="open(item.id)"><b>{{item.title}}</b><small>{{date(item.updatedAtUtc)}}</small></button><button class="conversation-delete" type="button" (click)="remove(item.id)" aria-label="حذف گفت‌وگو">×</button></div>} @empty {<p class="muted">هنوز گفت‌وگویی نداری.</p>}
  </aside>
  <section class="ai-chat-window"><div class="ai-chat-log" aria-live="polite">
   @for(item of messages();track $index){<article class="ai-bubble" [class.user]="item.role==='user'"><small>{{item.role==='user'?'شما':'دستیار روشن'}}</small><p>{{item.content}}</p>@if(item.role==='assistant' && item.id){<div class="ai-feedback"><span>این پاسخ چقدر مفید بود؟</span><button type="button" (click)="feedback(item.id!,5)" aria-label="پاسخ مفید بود">👍</button><button type="button" (click)="feedback(item.id!,1)" aria-label="پاسخ مفید نبود">👎</button></div>}</article>}
   @if(busy()){<article class="ai-bubble"><small>دستیار روشن</small><p>در حال بررسی منابع و آماده‌سازی پاسخ…</p></article>}
  </div>
  @if(notice()){<p class="ai-notice" role="status">{{notice()}}</p>}
  <form class="ai-chat-form" (ngSubmit)="send()"><textarea name="message" [(ngModel)]="prompt" maxlength="2000" required placeholder="مثلاً سفارش شماره من در چه وضعیتی است؟" [disabled]="busy()"></textarea><button class="btn btn-dark" [disabled]="busy() || prompt.trim().length<1">{{busy()?'در حال پاسخ…':'ارسال پیام'}}</button></form>
  <p class="ai-privacy">وضعیت ارتباط زنده: {{liveConnected()?'متصل':'در حالت بازیابی HTTP'}}. اطلاعات سفارش فقط پس از احراز هویت، فقط برای مالک سفارش و فقط هنگام پرسش درباره سفارش بازیابی می‌شود. اگر AI خارجی فعال باشد، متن پیام، بخش‌های مرتبط FAQ و خلاصه محدود سفارش برای پردازش به ارائه‌دهنده تنظیم‌شده ارسال می‌شود؛ آدرس و تلفن ارسال نمی‌شود. دستیار امکان تغییر سفارش یا عملیات مالی ندارد.</p>
  </section>
 </div>
 }
</main>`, styles: [`
.ai-chat-page{max-width:1200px;margin:auto;padding:42px 22px 76px;color:#29392f}.ai-chat-head{text-align:center;max-width:780px;margin:0 auto 28px}.ai-chat-head h1{font-size:clamp(2rem,4vw,3rem);margin:10px 0}.ai-chat-head p,.muted{color:#718075;line-height:1.9}.ai-chat-layout{display:grid;grid-template-columns:280px 1fr;gap:18px;min-height:620px}.ai-conversations,.ai-chat-window,.ai-login{background:#fff;border:1px solid #e6ebe4;border-radius:20px;padding:18px;box-shadow:0 12px 40px #263b2b08}.ai-conversations h2{font-size:1rem;margin:20px 0 10px}.conversation-entry{display:flex;align-items:center;gap:4px}.conversation-delete{border:0;background:#fff0f0;color:#a34b4b;border-radius:8px;padding:8px;cursor:pointer}.conversation-item{display:flex;width:100%;flex-direction:column;text-align:right;gap:5px;border:1px solid #edf0ea;background:#fafbf9;border-radius:12px;padding:11px;margin:7px 0;cursor:pointer;color:inherit}.conversation-item.active{border-color:#6b9272;background:#f0f6ef}.conversation-item small{color:#829087}.ai-chat-window{display:flex;flex-direction:column;min-width:0}.ai-chat-log{flex:1;min-height:430px;max-height:620px;overflow:auto;display:flex;flex-direction:column;gap:12px}.ai-bubble{max-width:86%;align-self:flex-start;background:#f3f6f1;border-radius:16px;padding:13px 16px}.ai-bubble.user{align-self:flex-end;background:#e8f1e8}.ai-bubble small{color:#728076;font-size:.75rem;font-weight:700}.ai-bubble p{line-height:1.9;white-space:pre-wrap;margin:5px 0}.ai-feedback{display:flex;align-items:center;gap:8px;color:#718075;font-size:.75rem}.ai-feedback button{border:0;background:#fff;border-radius:8px;padding:5px 8px;cursor:pointer}.ai-chat-form{display:flex;gap:10px;align-items:end;border-top:1px solid #edf0ea;padding-top:15px;margin-top:14px}.ai-chat-form textarea{flex:1;min-height:75px;border:1px solid #dfe6dc;border-radius:12px;padding:12px;font:inherit;resize:vertical}.ai-privacy,.ai-notice{font-size:.78rem;color:#77847a;line-height:1.8}.ai-notice{color:#4d7656}.ai-login{text-align:center;padding:50px 20px}.ai-login h2{margin-bottom:20px}@media(max-width:760px){.ai-chat-layout{grid-template-columns:1fr}.ai-conversations{order:2}.ai-chat-window{order:1}.ai-chat-form{flex-direction:column;align-items:stretch}.ai-bubble{max-width:100%}}
`] })
export class AssistantChatComponent implements OnDestroy {
 auth=inject(AuthService); private http=inject(HttpClient); private realtime=inject(RealtimeService); liveConnected=signal(false);
 conversations=signal<Conversation[]>([]); messages=signal<ChatMessage[]>([]); activeId=signal<string|null>(null); prompt=''; busy=signal(false); notice=signal('');
 constructor(){if(this.auth.isAuthenticated()){this.loadConversations();void this.realtime.connect(message=>this.receiveLiveMessage(message),notification=>this.receiveNotification(notification)).then(connected=>this.liveConnected.set(connected));}}
 ngOnDestroy(){void this.realtime.disconnect();}
 private receiveNotification(notification:LiveCustomerNotification){this.notice.set(`${notification.title}: ${notification.body}`);}
 private receiveLiveMessage(message:LiveAssistantMessage){if(message.conversationId!==this.activeId())return;if(this.messages().some(x=>x.id===message.messageId))return;this.messages.update(items=>[...items,{id:message.messageId,role:'assistant',content:message.answer,engine:message.engine}]);}
 remove(id:string){if(!confirm('این گفت‌وگو و تاریخچه آن حذف شود؟'))return;this.http.delete(`/api/assistant/conversations/${id}`).subscribe({next:()=>{if(this.activeId()===id){this.activeId.set(null);this.messages.set([]);}this.loadConversations();this.notice.set('گفت‌وگو حذف شد.');},error:()=>this.notice.set('حذف گفت‌وگو ناموفق بود.')});}
 loadConversations(){this.http.get<Conversation[]>('/api/assistant/conversations').subscribe({next:x=>this.conversations.set(x),error:()=>this.notice.set('دریافت تاریخچه گفت‌وگوها ناموفق بود.')});}
 create(){this.busy.set(true);this.http.post<{id:string}>('/api/assistant/conversations',{}).subscribe({next:x=>{this.busy.set(false);this.activeId.set(x.id);this.messages.set([{role:'assistant',content:'سلام! می‌توانی درباره راهنمای فروشگاه یا سفارش‌های خودت سؤال کنی.'}]);this.loadConversations();},error:()=>{this.busy.set(false);this.notice.set('ایجاد گفت‌وگوی جدید ناموفق بود.');}});}
 open(id:string){this.activeId.set(id);this.http.get<{messages:{id:number;role:'user'|'assistant';content:string;engine:string}[]}>(`/api/assistant/conversations/${id}`).subscribe({next:x=>this.messages.set(x.messages),error:()=>this.notice.set('دریافت گفت‌وگو ناموفق بود.')});}
 send(){const text=this.prompt.trim();if(!text||this.busy())return;if(!this.activeId()){this.createThenSend(text);return;}this.sendToActive(text);}
 private createThenSend(text:string){this.busy.set(true);this.http.post<{id:string}>('/api/assistant/conversations',{}).subscribe({next:x=>{this.activeId.set(x.id);this.messages.set([]);this.prompt='';this.sendToActive(text);},error:()=>{this.busy.set(false);this.notice.set('ایجاد گفت‌وگو ناموفق بود.');}});}
 private sendToActive(text:string){const id=this.activeId();if(!id)return;this.prompt='';this.messages.update(x=>[...x,{role:'user',content:text}]);this.busy.set(true);this.http.post<{messageId:number;answer:string;engine:string}>(`/api/assistant/conversations/${id}/messages`,{message:text}).subscribe({next:x=>{if(!this.messages().some(item=>item.id===x.messageId))this.messages.update(items=>[...items,{id:x.messageId,role:'assistant',content:x.answer,engine:x.engine}]);this.busy.set(false);this.loadConversations();},error:()=>{this.busy.set(false);this.notice.set('ارسال پیام انجام نشد. اتصال API را بررسی کن.');}});}
 feedback(id:number,rating:number){this.http.post<{message:string}>('/api/assistant/conversations/feedback',{messageId:id,rating}).subscribe({next:x=>this.notice.set(x.message),error:()=>this.notice.set('ثبت بازخورد انجام نشد یا قبلاً ثبت شده است.')});}
 date(value:string){return new Intl.DateTimeFormat('fa-IR',{dateStyle:'short'}).format(new Date(value));}
}
