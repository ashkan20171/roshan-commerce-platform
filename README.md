# Roshan Store — Angular Edition

نسخه بازطراحی و مهاجرت‌یافته فروشگاه روشن از HTML/CSS/JavaScript به Angular 20 با معماری standalone و مسیریابی Angular.

## راه‌اندازی

```bash
npm install
npm start
```

سپس `http://localhost:4200` را باز کنید.

## ساخت نسخه انتشار

```bash
npm run build
```

خروجی production در `dist/roshan-store/browser` تولید می‌شود.

## ساختار

- `src/app/core`: سرویس‌های سبد خرید، علاقه‌مندی، مقایسه و SEO
- `src/app/data`: مدل و داده محصولات نمونه
- `src/app/shared`: کامپوننت کارت محصول
- `src/app/pages`: صفحات خانه، فروشگاه، جزئیات محصول، مقایسه، سبد و صفحات محتوایی
- `public/assets`: فونت Vazirmatn، تصاویر و نشان فروشگاه

## قابلیت‌ها

- Angular standalone components و Angular Router
- سبد خرید واکنش‌گرا با Signals و ذخیره در localStorage
- جست‌وجو، فیلتر چنددسته‌ای، بازه حداقل/حداکثر قیمت و مرتب‌سازی محصولات
- مقایسه هم‌زمان حداکثر سه محصول با ذخیره انتخاب‌ها در localStorage
- نمایش شمارنده مقایسه در سربرگ و جدول مقایسه واکنش‌گرا
- صفحات اصلی فروشگاه، محصول، سبد، تکمیل سفارش، حساب، درباره، تماس و FAQ
- طراحی RTL فارسی و واکنش‌گرا، فونت محلی و تصاویر محلی
- عنوان و توضیحات متای پویا برای مسیرها، Open Graph، canonical اولیه و preload فونت
- اتصال کاتالوگ، حساب کاربری و ثبت سفارش به ASP.NET Core API
- پنل مدیریت محافظت‌شده برای محصولات، دسته‌بندی‌ها، سفارش‌ها و مشتریان
- فرم‌ها و وضعیت‌های بارگذاری/خطا با اعلام شفاف قابلیت‌هایی که هنوز به سرویس بیرونی نیاز دارند

## نکته مهم درباره فروش واقعی

نسخه اولیه یک قالب فرانت‌اند با داده نمونه بود؛ فازهای بعدی آن را به Angular متصل به ASP.NET Core Web API و SQL Server تبدیل کرده‌اند. ثبت سفارش و مدیریت کاتالوگ در API انجام می‌شود و پنل مدیریت در مسیر `/admin` در دسترس مدیران است. با این حال درگاه پرداخت واقعی، نرخ‌دهی و رهگیری شرکت حمل‌ونقل، بارگذاری فایل تصویر، بازپرداخت و ارسال ایمیل/SMS هنوز پیاده‌سازی نشده‌اند. پیام‌های رابط کاربری این محدودیت‌ها را پنهان نمی‌کنند. پیش از انتشار، دامنه canonical، اطلاعات تماس، سیاست‌های ارسال و بازگشت و اطلاعات واقعی محصولات را جایگزین کنید.

## SEO و رندر سمت سرور

متادیتا و ساختار معنایی پایه اضافه شده است؛ برای SEO رقابتی و ایندکس مطمئن صفحات محصول، مرحله بعد باید Angular SSR/Prerender، sitemap.xml، robots.txt، داده ساختاریافته Product/Organization/Breadcrumb، صفحات دسته‌بندی قابل ایندکس، تصاویر واقعی محصول و Core Web Vitals را تکمیل کند. صرف SPA و متا تگ‌ها به‌تنهایی «SEO بسیار بالا» را تضمین نمی‌کند.

## Windows installation and troubleshooting

```powershell
npm install
npm start
```

The Vazirmatn font files are served from `public/assets/fonts` and referenced from the site root as `/assets/fonts/...`. Do not change these URLs to `assets/fonts/...` in `src/styles.css`, because Angular's CSS resource resolver will treat that as a source-relative file.

If npm reports that install scripts were blocked, review the list and approve the `esbuild` install script (required by the Angular build tool) using the npm command suggested by your installed npm version. The optional native packages `lmdb`, `msgpackr-extract`, and `@parcel/watcher` should only be approved if you understand why your environment needs them.

To build for production:

```powershell
npm run build
```



## فاز دوم — تجربه خرید و مقایسه

- اضافه شدن سرویس مستقل `CompareService` مبتنی بر Angular Signals.
- انتخاب و حذف محصولات از مقایسه و نگهداری انتخاب‌ها در localStorage.
- محدودیت سه محصول برای جلوگیری از جدول‌های بیش‌ازحد عریض.
- صفحه `/compare` با جدول مقایسه دسته‌بندی، قیمت فعلی، قیمت قبلی، رنگ/حس و توضیحات محصول.
- دسترسی سریع به مقایسه از کارت محصولات و شمارنده در سربرگ.
- توسعه فیلتر قیمت به بازه حداقل و حداکثر و افزودن مرتب‌سازی الفبایی.

این فاز همچنان فرانت‌اندی است و اطلاعات محصولات از داده نمونه محلی خوانده می‌شود.

## فاز سوم — بک‌اند و پایگاه داده

در این نسخه زیرساخت ASP.NET Core Web API و SQL Server به پوشه `backend` اضافه شده است.

- پروژه `backend/src/Roshan.Store.Api` بر پایه .NET 10 و EF Core 10
- مدل‌های مشتری، دسته‌بندی، محصول، سفارش و اقلام سفارش
- ثبت‌نام و ورود با هش امن گذرواژه و JWT
- فهرست محصولات با جست‌وجو، فیلتر، مرتب‌سازی و صفحه‌بندی
- ایجاد و مشاهده سفارش‌های مشتری با محاسبه قیمت و کنترل موجودی در سمت سرور
- API مدیریتی محافظت‌شده با نقش Admin
- داده اولیه دسته‌بندی‌ها و شش محصول نمونه
- Swagger، Health Check و CORS محدود به کلاینت محلی
- سرویس Angular تایپ‌شده `CatalogApiService` و پراکسی `/api` برای مرحله اتصال صفحات

### راه‌اندازی بک‌اند

راهنمای کامل اتصال SQL Server، تنظیم JWT و اجرای Migration در `backend/README.md` قرار دارد.

**مرز فاز سوم در زمان تحویل آن:** سرویس HTTP آماده بود اما صفحات هنوز متصل نشده بودند؛ اتصال صفحات در فاز چهارم انجام شده است. درگاه پرداخت و سرویس ارسال همچنان متصل نیستند.

## فاز چهارم — یکپارچه‌سازی API

- صفحه خانه، فهرست محصولات و جزئیات محصول اکنون اطلاعات را از API دریافت می‌کنند.
- ثبت‌نام و ورود ایمیل/گذرواژه به API متصل شده‌اند.
- توکن JWT در sessionStorage نگهداری و با HTTP interceptor به درخواست‌های API افزوده می‌شود.
- حساب کاربری تاریخچه سفارش‌های مشتری را از API می‌گیرد.
- Checkout سفارش را با شناسه و تعداد محصولات ثبت می‌کند؛ قیمت و موجودی فقط در سمت سرور محاسبه و اعتبارسنجی می‌شوند.
- مقایسه محصولات پس از بارگذاری مجدد از API بازیابی می‌شود.
- برای اجرای کامل، راهنمای `backend/README.md` را دنبال کنید و ابتدا migration دیتابیس را بسازید.


## فاز پنجم — پنل مدیریت

پس از ساخت حساب مدیر طبق راهنمای `backend/README.md`، با همان حساب وارد `/account` شوید و از مسیر `/admin` پنل مدیریت را باز کنید. پنل شامل داشبورد فروش، مدیریت محصولات و دسته‌بندی‌ها، پیگیری سفارش‌ها و فهرست مشتریان است. مسیرهای مدیریتی سمت سرور همگی به نقش `Admin` محدود شده‌اند.

در بخش سفارش‌ها، وضعیت‌های قابل انتخاب عبارت‌اند از: در انتظار پرداخت، پرداخت‌شده، در حال پردازش، ارسال‌شده، تحویل‌شده و لغوشده. اتصال درگاه پرداخت، محاسبه هزینه ارسال و بارگذاری فایل تصویر محصول هنوز در این فاز پیاده‌سازی نشده‌اند.

## Phase 6 — Operations, inventory and commerce

Phase 6 adds:
- Coupon administration (`Percent` or fixed-amount discounts), activation windows, minimum basket amount and usage limits. Coupon codes are applied and usage-counted transactionally when the order is created.
- Stock adjustment ledger with reason/reference and balance-after snapshots. Order placement and eligible order cancellation are also recorded in the ledger.
- Sales reporting by day for paid, processing, shipped and delivered orders.
- Customer return requests for shipped/delivered orders and an admin review workflow (requested, approved, rejected, received, refunded).
- Admin screens for inventory, coupons, sales reports and returns; customers can submit a return request from account order history.

### Database migration

The new entities and order fields require an EF Core migration. If the Phase 5 `InitialCreate` migration already exists in your source tree, run from `backend/src/Roshan.Store.Api`:

```powershell
dotnet ef migrations add Phase6Operations
dotnet ef database update
```

If this is a fresh checkout with no migrations at all, create one migration containing the complete current schema instead:

```powershell
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Do not create both migrations on a fresh checkout. Back up an existing database before applying schema changes.

### Phase 6 API additions

| Method | Endpoint | Purpose |
|---|---|---|
| GET/POST/PUT/DELETE | `/api/admin/coupons` | Coupon management |
| POST | `/api/admin/inventory/adjust` | Adjust stock with audit ledger |
| GET | `/api/admin/inventory/movements` | Recent stock movements |
| GET | `/api/admin/reports/sales` | Daily sales summary; optional `from` and `to` query parameters |
| GET | `/api/admin/returns` | Return requests for admin review |
| PATCH | `/api/admin/returns/{id}` | Update return status and note |
| POST | `/api/orders/{id}/returns` | Customer return request |

Coupon values use the same currency unit as product prices (currently displayed as تومان). Fixed discounts cannot reduce an order below zero. This phase does not integrate a payment gateway, execute a bank refund, or connect to a carrier; `Refunded` is an operational status only and must not be interpreted as a completed financial refund.

## Phase 7 additions
Phase 7 adds verified-purchase reviews with Admin moderation, Admin product image upload (JPEG/PNG/WebP, maximum 5 MB), configurable shipping estimates, optional SMTP order confirmation, and Product JSON-LD metadata. Review submissions require a delivered order containing the product; public visitors see approved reviews only.

### Phase 7 database migration
From `backend/src/Roshan.Store.Api`, run `dotnet tool restore` and then `dotnet ef migrations add Phase7Reviews` followed by `dotnet ef database update` when upgrading an existing database. For a completely new database with no migrations, create `InitialCreate` instead. Do not create a second initial migration on top of existing migration history.

### Optional SMTP configuration
Use User Secrets or environment variables for `Email:SmtpHost`, `Email:SmtpPort`, `Email:EnableSsl`, `Email:From`, `Email:Username`, and `Email:Password`. SMTP is skipped when no host/from address is configured. Do not commit credentials.

### Payment and shipping scope
The shipping quote is a configurable flat-rate estimate; no carrier is connected. The payment API intentionally fails closed until a provider-specific adapter and signed callback/webhook are implemented. No card/bank charge is simulated or claimed as successful. Choose the intended payment provider before enabling real payments.

### Phase 7 API additions
- `GET /api/products/{productId}/reviews` — public, approved reviews and rating summary.
- `POST /api/products/{productId}/reviews` — authenticated verified-purchase review submission.
- `GET /api/admin/reviews` and `PATCH /api/admin/reviews/{id}/moderation` — Admin moderation.
- `POST /api/admin/uploads/product-image` — Admin-only image upload.
- `POST /api/shipping/quote` — informational shipping quote.
- `POST /api/payments/orders/{orderId}/session` — deliberately unavailable until a provider adapter is implemented.

## Phase 8 — operational hardening

Phase 8 adds per-IP API rate limiting (stricter limits for authentication and payment initiation), security response headers, liveness/readiness checks, admin audit history, and a payment-attempt ledger. Admins can inspect payment attempts and admin mutations in `/admin`.

- `GET /health/live` checks process liveness.
- `GET /health/ready` checks SQL Server connectivity and returns 503 when the database is unavailable.
- `GET /api/admin/audit-logs` and `GET /api/admin/payments` require an Admin JWT.
- `GET /api/payments/orders/{orderId}` returns only the authenticated customer's attempts for their own order.

Payment remains disabled until a provider is selected and securely integrated. Phase 8 records initiation attempts as `ProviderNotConfigured`; it never simulates a successful payment. See `PHASE8-CHANGELOG.md` for migration and production notes.

## Phase 8 — security and operations

- Per-IP request throttling: 180 requests/minute globally, 8/minute for authentication and 12/minute for payment initiation.
- API security headers and HSTS outside Development.
- Liveness (`/health/live`) and SQL readiness (`/health/ready`) endpoints.
- Admin mutation audit history and payment-attempt monitoring in the management panel.
- Payment attempts are recorded but remain `ProviderNotConfigured` until a real gateway is selected and integrated. No payment is simulated or marked as successful.
- Database upgrade instructions are in `PHASE8-CHANGELOG.md` and `backend/README.md`.

## Phase 10 — CI, tests and operational readiness

Phase 10 adds GitHub Actions checks, backend payment-gateway unit tests, dependency-free frontend architecture tests, consistent Problem Details handling for unhandled API errors, and a SQL Server Docker backup script. See `PHASE10-CHANGELOG.md` and `docs/PRODUCTION-READINESS.md` before deployment.

Run checks locally:

```powershell
npm install
npm test
npm run build
cd backend
dotnet restore Roshan.Store.slnx
dotnet build Roshan.Store.slnx -c Release
dotnet test Roshan.Store.slnx -c Release
```


## Phase 11 — CRM, loyalty and finance operations

The admin workspace now includes customer lifetime order summaries, loyalty transaction history and a manual income/expense register. Customers can view their loyalty balance and history from their account page. Loyalty rewards are granted by an administrator only after delivery is recorded (1 point per 100,000 Toman), and duplicate rewards for the same order are blocked by a database uniqueness constraint.

New admin API routes: `/api/admin/business/crm/summary`, `/api/admin/business/loyalty/transactions`, `/api/admin/business/loyalty/adjustments`, `/api/admin/business/loyalty/award-delivered/{orderId}`, `/api/admin/business/finance/entries`, and `/api/admin/business/finance/summary`. Customer route: `/api/account/loyalty`.

The finance register is not double-entry accounting. Manual income/expenses and recognized order sales are intentionally reported separately. Tax, COGS, payment settlement, bank reconciliation and statutory financial reporting are not included. Loyalty redemption and expiry are also not included. See `PHASE11-CHANGELOG.md`.


## Phase 12 — Customer experience

- Wallet ledger with serializable points conversion and server-side balance validation.
- Bronze/Silver/Gold/VIP membership tier calculated from delivered orders in the trailing 12 months.
- Random persisted referral codes; referral rewards are credited to both customers only after the referred customer's order is marked delivered.
- Customer support tickets, threaded replies, admin ticket queue and in-app notifications.
- Customer notification inbox refreshes periodically; support conversations poll every 20 seconds. This is near-real-time polling, not SignalR/WebSockets.

See `PHASE12-CHANGELOG.md` for API routes, reward rules and limitations.

### Phase 12 database update
For an existing Phase 11 database, run from `backend/src/Roshan.Store.Api`:

```powershell
dotnet ef migrations add Phase12CustomerExperience
dotnet ef database update
```

For a new database without migration history, use `InitialCreate` instead of `Phase12CustomerExperience`.


## Phase 13 — Discovery & Marketing
- Open `/discover` for Persian-friendly relevance search, personalized recommendations and active campaigns.
- Administrators can manage campaigns at `/admin/campaigns`.
- Marketing analytics API: `GET /api/admin/marketing/analytics` (Admin role).
- Create and apply the database migration: `dotnet ef migrations add Phase13MarketingCampaigns` then `dotnet ef database update`.
- Search currently uses a bounded, explainable synonym/relevance engine rather than a third-party generative AI service.
See `PHASE13-CHANGELOG.md` for scope and limitations.


## Phase 14 — Guided shopping and newsletter

- Shopping assistant: `/assistant` (catalog-rule recommendations, not generative AI).
- Newsletter subscription: persistent API endpoint with explicit consent and normalized unique email.
- See `PHASE14-CHANGELOG.md` for migration and limitations.

## فاز پانزدهم — دستیار خرید متصل به AI (اختیاری)

دستیار خرید اکنون از آداپتور سروری OpenAI-compatible پشتیبانی می‌کند. در صورت تنظیم `AI:ApiKey`، پیام مشتری همراه با اطلاعات عمومی محصولات منتخب برای مدل ارسال می‌شود و پاسخ با برچسب «پاسخ با هوش مصنوعی» نمایش داده می‌شود. در صورت نبود کلید یا در دسترس نبودن سرویس، پیشنهادهای مبتنی بر قواعد کاتالوگ فعال می‌مانند.

کلید را فقط در User Secrets یا متغیر محیطی `AI__ApiKey` قرار دهید؛ هرگز در Angular یا فایل‌های قابل انتشار قرار ندهید. برای Docker از `AI_API_KEY`، `AI_BASE_URL` و `AI_MODEL` در `.env` استفاده کنید. فقط HTTPS پذیرفته می‌شود. پیام کاربر و خلاصه اطلاعات عمومی حداکثر پنج محصول به ارائه‌دهنده ارسال می‌شود؛ داده‌های حساب، سفارش و آدرس ارسال نمی‌شوند. این دستیار به داده‌های خصوصی مشتری یا وضعیت پرداخت دسترسی ندارد.

جزئیات تنظیمات، محدودیت‌ها و حریم خصوصی در `PHASE15-CHANGELOG.md` آمده است. این فاز Migration دیتابیس ندارد.


## Phase 16 — Conversational AI & Support Knowledge

See `PHASE16-CHANGELOG.md` for authenticated assistant conversations, customer-scoped order summaries, knowledge retrieval, feedback, and admin AI usage controls. Run `dotnet ef migrations add Phase16AssistantPlatform` and `dotnet ef database update` against an existing Phase 15 database.


## Phase 17 — Real-time and AI governance
- Authenticated SignalR updates for assistant replies, order/shipment notifications, and support replies.
- Read-only intent router for shopping, own-order lookup, and FAQ support.
- Daily per-customer/global AI request caps and estimated spend guard.
- AI admin analytics include agent usage and estimated token/cost metrics.
- See `PHASE17-CHANGELOG.md` for configuration, migration, and deployment caveats.


## Phase 18 — Marketplace foundation

- Seller onboarding and administrator approval: `/vendor` and `/admin/vendors`.
- Public seller pages: `/stores/:slug`.
- Approved vendors can submit products for a separate administrator review. Unapproved vendor products are hidden from the public catalogue and cannot be purchased.
- Vendor order views contain only that vendor's order lines and omit customer delivery details.
- Commission is snapshotted by the API when an order is created. Displayed vendor earnings are estimates, not payable balances or bank settlements.
- Existing products remain platform-owned unless explicitly assigned to a vendor.

For an existing Phase 17 database, back up first and apply `database/phase18-upgrade.sql`, or create and apply an EF migration named `Phase18Marketplace` from the source. Do not run `InitialCreate` against an existing database.

## فاز نوزدهم — مالی Marketplace، تسویه فروشندگان و چند انبار

- ایجاد گروه سفارش مستقل برای هر فروشنده از روی اقلام سفارش.
- تخصیص تخفیف کوپن به اقلام سفارش قبل از محاسبه سهم فروشنده و کمیسیون پلتفرم.
- ثبت اعتبار فروشنده در دفتر مالی فقط پس از تحویل سفارش و با کلید مرجع یکتا برای جلوگیری از ثبت تکراری.
- ثبت درخواست برداشت، رزرو موجودی، تأیید/رد مدیر و ثبت مرجع انتقال دستی.
- مدیریت چند انبار و موجودی هر محصول در انبارهای فروشنده.
- کاهش موجودی انبار هنگام سفارش و بازگرداندن موجودی در لغو سفارش.
- پنل فروشنده برای مشاهده دفتر مالی، درخواست برداشت و مدیریت انبارها.
- پنل مدیر برای بررسی درخواست‌های برداشت و ثبت پرداخت دستی.

### ارتقای دیتابیس فاز ۱۹
برای دیتابیس موجود فاز ۱۸، ابتدا Backup بگیر و سپس `database/phase19-upgrade.sql` را در SQL Server Management Studio اجرا کن. این اسکریپت گروه سفارش‌های فروشندگان قبلی، اعتبار سفارش‌های تحویل‌شده و انبار اصلی اولیه را نیز ایجاد می‌کند. روی دیتابیس موجود از `InitialCreate` استفاده نکن.

### مرزهای مالی
تأیید درخواست برداشت به معنی انتقال پول نیست. انتقال بانکی خارج از برنامه انجام می‌شود و مدیر پس از تطبیق رسید، شماره مرجع را ثبت می‌کند. هزینه ارسال و بازخرید اعتبار کیف پول مشتری هنوز بین فروشندگان تخصیص داده نمی‌شوند؛ پیش از تسویه Production باید سیاست تخصیص آن‌ها، مالیات، مرجوعی و Chargeback مشخص شود.

## Phase 20 — vendor fulfillment and returns

Phase 20 adds separate seller shipments and tracking, shipping-cost allocation per vendor order group, customer return requests, seller/admin review workflows, and an internal vendor KYC review flow. See [PHASE20-CHANGELOG.md](PHASE20-CHANGELOG.md) for routes and business rules. For an existing Phase 19 SQL Server database, back up first and run `database/phase20-upgrade.sql` once. Seller-reported delivery does not credit the seller until an administrator confirms it. Return approval does not automatically refund money. Carrier integrations and external identity verification are not configured.

## Phase 21 — Financial operations

Phase 21 adds customer refund requests, administrator refund review, provider-reference recording after externally confirmed refunds, manual statement-line reconciliation, exact incoming-payment matching and a financial operations summary. See `PHASE21-CHANGELOG.md` and `database/phase21-upgrade.sql`. The payment gateway remains fail-closed until a real provider adapter and verified callback flow are configured.
- Administrator financial operations UI: `/admin/finance` (refund review and manual statement reconciliation).


## Phase 22 — Double-entry accounting

See `PHASE22-CHANGELOG.md` for chart of accounts, journal posting, trial balance, income statement, balance sheet, API routes and SQL upgrade instructions. The accounting workspace is available at `/admin/accounting`.


## Phase 23 — Accounting automation

Phase 23 adds fiscal periods, idempotent posting of operational payment/delivery/payout/refund events, and period closing controls. Run `database/phase23-upgrade.sql` after backing up the Phase 22 database. See `PHASE23-CHANGELOG.md` and `reports/stimulsoft/PHASE23-INTEGRATION.md` for accounting mappings and report data sources.

## Phase 24 — Supply Chain & Warehouse Operations

Phase 24 adds the secured administration workspace at `/admin/supply-chain` for central warehouses, suppliers, purchase orders, stock receipts, warehouse inventory, reorder alerts, and inventory valuation. The backend exposes `/api/admin/supply-chain/*` endpoints under the `AdminOnly` policy. Apply `database/phase24-upgrade.sql` to a backed-up Phase 23 SQL Server database before using these features. See [PHASE24-CHANGELOG.md](PHASE24-CHANGELOG.md) for the workflow, API list, costing behavior, and limitations.


## Phase 25 – CRM, RFM & Marketing Operations

- Admin CRM at `/admin/crm` with customer segmentation based on delivered-order recency, frequency and monetary value.
- Internal customer notes with admin attribution.
- Authenticated cart snapshots priced from server-side product records.
- Abandoned-cart review after one hour of inactivity; customers with a later non-cancelled order are excluded.
- Email reminder outbox requires active newsletter consent and unique idempotency keys. It queues messages only; no email is sent until a provider is configured.
- SQL Server upgrade: `database/phase25-upgrade.sql`; destructive rollback: `database/phase25-rollback.sql`.

Upgrade an existing Phase 24 database after taking a backup. Apply `database/phase25-upgrade.sql` in SSMS.
"# roshan-commerce-platform" 
