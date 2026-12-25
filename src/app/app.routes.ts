import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home.component';
import { ProductsComponent } from './pages/products.component';
import { ProductComponent } from './pages/product.component';
import { CartComponent } from './pages/cart.component';
import { ContentPageComponent } from './pages/content-page.component';
import { CompareComponent } from './pages/compare.component';
import { AccountComponent } from './pages/account.component';
import { CheckoutComponent } from './pages/checkout.component';
import { AdminComponent } from './pages/admin.component';
import { SupportComponent } from './pages/support.component';
import { DiscoverComponent } from './pages/discover.component';
import { AdminCampaignsComponent } from './pages/admin-campaigns.component';
import { AssistantComponent } from './pages/assistant.component';
import { AssistantChatComponent } from './pages/assistant-chat.component';
import { AdminAiComponent } from './pages/admin-ai.component';
import { VendorPortalComponent } from './pages/vendor-portal.component';
import { AdminVendorsComponent } from './pages/admin-vendors.component';
import { AdminFinanceComponent } from './pages/admin-finance.component';
import { AdminAccountingComponent } from './pages/admin-accounting.component';
import { AdminSupplyChainComponent } from './pages/admin-supply-chain.component';
import { AdminCrmComponent } from './pages/admin-crm.component';
import { VendorStoreComponent } from './pages/vendor-store.component';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from './core/auth.service';
const adminGuard = () => { const auth = inject(AuthService); const router = inject(Router); return auth.user()?.role === 'Admin' ? true : router.createUrlTree(['/account']); };
const assistantGuard = () => { const auth = inject(AuthService); const router = inject(Router); return auth.isAuthenticated() ? true : router.createUrlTree(['/account']); };
export const routes: Routes = [
 {path:'', component:HomeComponent, data:{title:'روشن | انتخاب‌هایی برای حالِ بهتر',description:'چیزهای خوب برای خانه و خودمراقبتی؛ با دقت انتخاب شده برای حال بهتر.'}},
 {path:'assistant-chat',component:AssistantChatComponent,canActivate:[assistantGuard],data:{title:'دستیار هوشمند پشتیبانی | روشن'}},
 {path:'assistant',component:AssistantComponent,data:{title:'دستیار خرید روشن',description:'کمک به انتخاب محصولات مناسب از کاتالوگ فروشگاه روشن.'}},
 {path:'discover',component:DiscoverComponent,data:{title:'کشف محصولات هوشمند | روشن',description:'جست‌وجوی هوشمند و پیشنهادهای متناسب با سلیقه شما.'}},
 {path:'products',component:ProductsComponent,data:{title:'فروشگاه روشن | محصولات خانه و مراقبت',description:'خرید محصولات منتخب خانه، مراقبت شخصی، رایحه و نوشت‌افزار از فروشگاه روشن.'}},
 {path:'product/:id',component:ProductComponent}, {path:'cart',component:CartComponent,data:{title:'سبد خرید | روشن',description:'مرور و مدیریت انتخاب‌ها در سبد خرید فروشگاه روشن.'}},
 {path:'compare',component:CompareComponent,data:{title:'مقایسه محصولات | روشن',description:'مقایسه قیمت و مشخصات محصولات فروشگاه روشن.'}},
 {path:'checkout',component:CheckoutComponent,data:{title:'تکمیل سفارش | روشن',description:'ثبت سفارش در فروشگاه روشن.'}},
 {path:'account',component:AccountComponent,data:{title:'حساب کاربری | روشن',description:'مدیریت حساب و سفارش‌های فروشگاه روشن.'}},
 {path:'support',component:SupportComponent,data:{title:'پشتیبانی | روشن',description:'ثبت و پیگیری درخواست‌های پشتیبانی فروشگاه روشن.'}},
 {path:'stores/:slug',component:VendorStoreComponent,data:{title:'فروشگاه فروشنده | روشن'}},
 {path:'vendor',component:VendorPortalComponent,canActivate:[assistantGuard],data:{title:'مرکز فروشندگان | روشن'}},
 {path:'admin/vendors',component:AdminVendorsComponent,canActivate:[adminGuard],data:{title:'مدیریت فروشندگان | روشن'}},
 {path:'admin/finance',component:AdminFinanceComponent,canActivate:[adminGuard],data:{title:'مرکز عملیات مالی | روشن'}},
 {path:'admin/accounting',component:AdminAccountingComponent,canActivate:[adminGuard],data:{title:'مرکز حسابداری | روشن'}},
 {path:'admin/supply-chain',component:AdminSupplyChainComponent,canActivate:[adminGuard],data:{title:'انبار و زنجیره تأمین | روشن'}},
 {path:'admin/crm',component:AdminCrmComponent,canActivate:[adminGuard],data:{title:'مدیریت ارتباط با مشتریان | روشن'}},
 {path:'admin/ai',component:AdminAiComponent,canActivate:[adminGuard],data:{title:'مرکز کنترل هوش مصنوعی | روشن'}},
 {path:'admin/campaigns',component:AdminCampaignsComponent,canActivate:[adminGuard],data:{title:'مدیریت کمپین‌ها | روشن'}},
 {path:'admin',component:AdminComponent,canActivate:[adminGuard],data:{title:'پنل مدیریت | روشن'}},
 {path:'about',component:ContentPageComponent,data:{page:'about',title:'داستان روشن | درباره ما'}},
 {path:'contact',component:ContentPageComponent,data:{page:'contact',title:'ارتباط با روشن'}},
 {path:'faq',component:ContentPageComponent,data:{page:'faq',title:'پرسش‌های پرتکرار | روشن'}},
 {path:'**',redirectTo:''}
];
