import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const read = (path) => readFile(new URL(path, import.meta.url), 'utf8');

test('Angular app registers the authentication interceptor', async () => {
  const source = await read('../src/main.ts');
  assert.match(source, /withInterceptors\s*\(/);
  assert.match(source, /authInterceptor/);
});

test('checkout uses the server order API instead of trusting client totals', async () => {
  const source = await read('../src/app/pages/checkout.component.ts');
  assert.match(source, /OrdersApiService/);
  assert.match(source, /createOrder|create\(/i);
});

test('payment gateway remains fail-closed until a provider is configured', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/IPaymentGateway.cs');
  assert.match(source, /UnconfiguredPaymentGateway/);
  assert.match(source, /ProviderNotConfigured/);
  assert.match(source, /PAYMENT_PROVIDER_NOT_CONFIGURED/);
});

test('admin controllers require the AdminOnly policy', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  assert.match(source, /Authorize\(Policy\s*=\s*"AdminOnly"\)/);
});

test('production Docker compose does not publish the API port directly', async () => {
  const source = await read('../docker-compose.yml');
  const apiBlock = source.split('\n  api:\n')[1]?.split('\n  web:\n')[0] ?? '';
  assert.match(apiBlock, /expose:/);
  assert.doesNotMatch(apiBlock, /\n\s+ports:/);
});


test('phase 11 business endpoints are protected by the admin policy', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminBusinessController.cs');
  assert.match(source, /Authorize\(Policy\s*=\s*"AdminOnly"\)/);
  assert.match(source, /award-delivered/);
  assert.match(source, /finance\/entries/);
});

test('customer loyalty endpoint is authenticated and scoped to the current user', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AccountController.cs');
  assert.match(source, /Authorize/);
  assert.match(source, /ClaimTypes\.NameIdentifier/);
  assert.match(source, /Where\(x => x\.CustomerId == customerId\)/);
});

test('finance summary keeps order sales separate from manual ledger entries', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminBusinessController.cs');
  assert.match(source, /manualIncome/);
  assert.match(source, /recognizedOrderSales/);
  assert.match(source, /فروش سفارش‌ها جدا از درآمد\/هزینه دستی/);
});

test('phase 12 wallet redemption is authenticated, balance-checked and transactional', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/CustomerExperienceController.cs');
  assert.match(source, /Authorize/);
  assert.match(source, /BeginTransactionAsync\(System\.Data\.IsolationLevel\.Serializable/);
  assert.match(source, /points < request\.Points/);
  assert.match(source, /wallet\/redeem-points/);
});

test('referral rewards are issued only after a delivered qualifying order', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  assert.match(source, /order\.Status = "Delivered"/);
  assert.match(source, /PendingQualification/);
  assert.match(source, /REFERRAL-OWNER-/);
  assert.match(source, /REFERRAL-NEW-/);
});

test('support administration is restricted to administrators and creates customer notifications', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/CustomerExperienceController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /CustomerNotifications\.Add/);
  assert.match(source, /WaitingForCustomer/);
});

test('customer experience routes and account UI expose wallet, tiers and support', async () => {
  const routes = await read('../src/app/app.routes.ts');
  const account = await read('../src/app/pages/account.component.ts');
  assert.match(routes, /path:'support',component:SupportComponent/);
  assert.match(account, /wallet\/redeem-points/);
  assert.match(account, /customer-experience\/tier/);
  assert.match(account, /customer-experience\/notifications/);
});


test('phase 13 discovery search is bounded and returns relevance-ranked active products', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/DiscoveryController.cs');
  assert.match(source, /Take\(500\)/);
  assert.match(source, /Score = terms\.Sum/);
  assert.match(source, /StockQuantity > 0/);
});

test('phase 13 recommendations use the authenticated customer purchase categories when available', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/DiscoveryController.cs');
  assert.match(source, /ClaimTypes\.NameIdentifier/);
  assert.match(source, /preferredCategories/);
  assert.match(source, /OrderByDescending\(p => preferredCategories.Contains/);
});

test('campaign administration is protected and validates internal target paths', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/DiscoveryController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /TargetUrl.StartsWith\("\/\/"\)/);
});

test('discovery and campaign routes are exposed in Angular', async () => {
  const routes = await read('../src/app/app.routes.ts');
  assert.match(routes, /path:'discover',component:DiscoverComponent/);
  assert.match(routes, /path:'admin\/campaigns',component:AdminCampaignsComponent,canActivate:\[adminGuard\]/);
});


test('phase 15 assistant uses a server-side provider adapter and truthful fallback metadata', async () => {
  const controller = await read('../backend/src/Roshan.Store.Api/Controllers/EngagementController.cs');
  const service = await read('../backend/src/Roshan.Store.Api/Services/ShoppingAssistantService.cs');
  const program = await read('../backend/src/Roshan.Store.Api/Program.cs');
  assert.match(controller, /assistant\.GenerateAnswerAsync/);
  assert.match(controller, /StockQuantity > 0/);
  assert.match(controller, /EnableRateLimiting\("assistant"\)/);
  assert.match(service, /configuration\["AI:ApiKey"\]/);
  assert.match(service, /AuthenticationHeaderValue\("Bearer", apiKey\)/);
  assert.match(service, /catalog-rules-v2/);
  assert.match(service, /baseUri\.Scheme != Uri\.UriSchemeHttps/);
  assert.match(program, /AddHttpClient\("shopping-ai"/);
  assert.match(program, /AddPolicy\("assistant"/);
});

test('newsletter subscription requires explicit consent and stores normalized unique email', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/EngagementController.cs');
  const model = await read('../backend/src/Roshan.Store.Api/Data/RoshanDbContext.cs');
  assert.match(source, /request\.Consent/);
  assert.match(source, /ToLowerInvariant/);
  assert.match(model, /HasIndex\(x => x\.Email\)\.IsUnique\(\)/);
});

test('phase 14 assistant page is routed and linked from the storefront navigation', async () => {
  const routes = await read('../src/app/app.routes.ts');
  const app = await read('../src/app/app.component.ts');
  assert.match(routes, /path:'assistant',component:AssistantComponent/);
  assert.match(app, /routerLink="\/assistant"/);
});

test('newsletter footer calls the backend engagement endpoint instead of showing a fake success', async () => {
  const service = await read('../src/app/core/engagement.service.ts');
  const app = await read('../src/app/app.component.ts');
  assert.match(service, /api\/engagement\/newsletter\/subscribe/);
  assert.match(app, /this\.engagement\.subscribe/);
});


test('assistant UI distinguishes generative AI from catalogue fallback', async () => {
  const page = await read('../src/app/pages/assistant.component.ts');
  assert.match(page, /پاسخ با هوش مصنوعی/);
  assert.match(page, /پیشنهاد بر اساس کاتالوگ/);
  assert.match(page, /اطلاعات حساب و سفارش ارسال نمی‌شود/);
});


test('phase 16 assistant conversations are authenticated and scoped to the current customer', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AssistantConversationsController.cs');
  assert.match(source, /Authorize/);
  assert.match(source, /x => x\.CustomerId == CustomerId/);
  assert.match(source, /OrderByDescending\(x => x\.CreatedAtUtc\)\.Take\(5\)/);
  assert.doesNotMatch(source, /ShippingAddress|PhoneNumber/);
});

test('AI knowledge management and usage analytics require administrator policy', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AssistantConversationsController.cs');
  assert.match(source, /Route\("api\/admin\/ai"\)/);
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /AiUsageLogs/);
  assert.match(source, /KnowledgeArticles/);
});

test('phase 16 Angular assistant chat and admin AI routes are guarded', async () => {
  const routes = await read('../src/app/app.routes.ts');
  assert.match(routes, /path:'assistant-chat',component:AssistantChatComponent,canActivate:\[assistantGuard\]/);
  assert.match(routes, /path:'admin\/ai',component:AdminAiComponent,canActivate:\[adminGuard\]/);
});

test('phase 16 only loads the signed-in customer own order summaries when the question is order-related', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AssistantConversationsController.cs');
  assert.match(source, /needsOrderContext/);
  assert.match(source, /Where\(x => x\.CustomerId == CustomerId\)/);
  assert.match(source, /Take\(5\)/);
  assert.doesNotMatch(source, /ShippingAddress|PhoneNumber/);
});

test('knowledge retrieval supports embeddings with lexical fallback and HTTPS-only provider URLs', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/KnowledgeRetrievalService.cs');
  assert.match(source, /Cosine\(/);
  assert.match(source, /Tokens\(query\)/);
  assert.match(source, /Uri\.UriSchemeHttps/);
  assert.match(source, /AI:EmbeddingModel/);
});

test('assistant conversations have bounded history, deletion and unique customer feedback', async () => {
  const controller = await read('../backend/src/Roshan.Store.Api/Controllers/AssistantConversationsController.cs');
  const model = await read('../backend/src/Roshan.Store.Api/Data/RoshanDbContext.cs');
  assert.match(controller, /count >= 100/);
  assert.match(controller, /existingMessages >= 500/);
  assert.match(controller, /HttpDelete\("\{id:guid\}"\)/);
  assert.match(model, /HasIndex\(x => new \{ x\.MessageId, x\.CustomerId \}\)\.IsUnique\(\)/);
});


test('phase 17 SignalR hub is authenticated and groups connections by the signed-in customer', async () => {
  const hub = await read('../backend/src/Roshan.Store.Api/Services/StoreRealtimeHub.cs');
  const program = await read('../backend/src/Roshan.Store.Api/Program.cs');
  assert.match(hub, /\[Authorize\]/);
  assert.match(hub, /customer:\{customerId\}/);
  assert.match(program, /MapHub<StoreRealtimeHub>\("\/hubs\/store"\)/);
  assert.match(program, /StartsWithSegments\("\/hubs\/store"\)/);
});

test('phase 17 agent router exposes only read-only tools and never includes mutation tools', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/AiAgentServices.cs');
  assert.match(source, /catalog\.search/);
  assert.match(source, /own-orders\.read/);
  assert.match(source, /faq\.search/);
  assert.doesNotMatch(source, /payment\.capture|order\.cancel|wallet\.debit|refund\.execute/);
});

test('phase 17 AI budget caps user and global daily requests', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/AiAgentServices.cs');
  assert.match(source, /MaxGenerativeRequestsPerUserPerDay/);
  assert.match(source, /MaxGenerativeRequestsPerDay/);
  assert.match(source, /EstimatedDailyBudgetUsd/);
});

test('phase 17 usage logs persist agent and estimated token cost metrics', async () => {
  const model = await read('../backend/src/Roshan.Store.Api/Models/Entities.cs');
  const controller = await read('../backend/src/Roshan.Store.Api/Controllers/AssistantConversationsController.cs');
  assert.match(model, /EstimatedInputTokens/);
  assert.match(model, /EstimatedOutputTokens/);
  assert.match(model, /EstimatedCostUsd/);
  assert.match(controller, /AgentName = route.Name/);
});

test('phase 17 Angular client uses SignalR with the session JWT and HTTP fallback', async () => {
  const service = await read('../src/app/core/realtime.service.ts');
  const page = await read('../src/app/pages/assistant-chat.component.ts');
  assert.match(service, /@microsoft\/signalr/);
  assert.match(service, /accessTokenFactory/);
  assert.match(service, /withAutomaticReconnect/);
  assert.match(page, /در حالت بازیابی HTTP/);
});

test('phase 17 Nginx forwards SignalR websocket upgrade headers', async () => {
  const nginx = await read('../deploy/nginx.conf');
  assert.match(nginx, /location \/hubs\//);
  assert.match(nginx, /proxy_set_header Upgrade \$http_upgrade/);
  assert.match(nginx, /proxy_set_header Connection "upgrade"/);
});


test('phase 17 Angular development proxy forwards SignalR websocket traffic to the API', async () => {
  const proxy = JSON.parse(await read('../proxy.conf.json'));
  assert.equal(proxy['/hubs'].ws, true);
  assert.match(proxy['/hubs'].target, /^https:\/\//);
});


test('phase 18 vendor endpoints are owner-scoped and vendor product submissions require approval', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/VendorsController.cs');
  assert.match(source, /Authorize\(Roles = "Vendor"\)/);
  assert.match(source, /x => x\.CustomerId == customerId/);
  assert.match(source, /VendorApprovalStatus = "Pending"/);
  assert.match(source, /VendorId == vendor\.Id/);
});

test('phase 18 admin vendor approval is protected and product publishing is admin-only', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorsController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /vendor\.Customer!\.Role != "Admin"\) vendor\.Customer\.Role = "Vendor"/);
  assert.match(source, /product\.IsActive = true/);
});

test('phase 18 order items snapshot vendor commission on the server', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/OrderService.cs');
  assert.match(source, /CommissionRateSnapshot = product\.Vendor\?\.CommissionRate/);
  assert.match(source, /VendorNetAmount = Math\.Round/);
});

test('phase 18 public catalog excludes unapproved vendor products', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/ProductsController.cs');
  assert.match(source, /VendorId == null \|\| p\.VendorApprovalStatus == "Approved"/);
});

test('phase 18 Angular routes expose seller portal and protect vendor administration', async () => {
  const routes = await read('../src/app/app.routes.ts');
  assert.match(routes, /path:'vendor',component:VendorPortalComponent/);
  assert.match(routes, /path:'admin\/vendors',component:AdminVendorsComponent,canActivate:\[adminGuard\]/);
});

test('phase 18 public seller storefront only exposes approved vendor products', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/VendorsController.cs');
  assert.match(source, /HttpGet\("store\/{slug}"\)/);
  assert.match(source, /x => x\.Slug == slug && x\.Status == "Approved"/);
  assert.match(source, /x => x\.VendorId == vendor\.Id && x\.IsActive && x\.VendorApprovalStatus == "Approved"/);
});

test('rejecting a seller disables all of that seller products', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorsController.cs');
  assert.match(source, /ownedProducts = await db\.Products\.Where\(x => x\.VendorId == vendor\.Id\)/);
  assert.match(source, /product\.IsActive = false/);
});

test('phase 19 creates vendor order groups and allocates coupon discount before commission', async () => {
  const service = await read('../backend/src/Roshan.Store.Api/Services/OrderService.cs');
  const model = await read('../backend/src/Roshan.Store.Api/Models/Entities.cs');
  assert.match(service, /VendorOrderGroups\.Add/);
  assert.match(service, /LineDiscountAmount = allocatedDiscount/);
  assert.match(service, /CommissionRateSnapshot/);
  assert.match(model, /class VendorOrderGroup/);
  assert.match(model, /LineDiscountAmount/);
});

test('vendor payouts are authenticated, balance-checked and transactionally reserved', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/VendorFinanceController.cs');
  assert.match(source, /Authorize\(Roles = "Vendor"\)/);
  assert.match(source, /BeginTransactionAsync\(IsolationLevel\.Serializable/);
  assert.match(source, /balance < request\.Amount/);
  assert.match(source, /Type = "PayoutHold"/);
});

test('admin payout approval is not confused with bank transfer and paid state requires a reference', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorFinanceController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /mark-paid/);
  assert.match(source, /PaymentReference/);
  assert.match(source, /هنوز وجهی منتقل نشده است/);
});

test('payout rejection releases reserved vendor ledger balance idempotently', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorFinanceController.cs');
  assert.match(source, /PayoutRelease/);
  assert.match(source, /BeginTransactionAsync/);
  assert.match(source, /!await db\.VendorLedgerEntries\.AnyAsync/);
});

test('vendor inventory is owner-scoped and synchronized to product catalog stock', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/VendorFinanceController.cs');
  assert.match(source, /x\.VendorId == vendor\.Id/);
  assert.match(source, /x\.Id == request\.WarehouseId && x\.VendorId == vendor\.Id/);
  assert.match(source, /product\.StockQuantity = total \+ request\.Quantity/);
  assert.match(source, /BeginTransactionAsync\(IsolationLevel\.Serializable/);
});

test('checkout decrements vendor warehouse inventory and cancellation restores it', async () => {
  const checkout = await read('../backend/src/Roshan.Store.Api/Services/OrderService.cs');
  const admin = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  assert.match(checkout, /db\.VendorInventories\.Where/);
  assert.match(checkout, /inventory\.Quantity -= take/);
  assert.match(admin, /inventory\.Quantity \+= line\.Quantity/);
});

test('delivered vendor order groups create a unique ledger credit and are not credited twice', async () => {
  const admin = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  const model = await read('../backend/src/Roshan.Store.Api/Data/RoshanDbContext.cs');
  assert.match(admin, /ReferenceType == "VendorOrderGroup"/);
  assert.match(admin, /Type = "OrderCredit"/);
  assert.match(model, /HasIndex\(x => new \{ x\.VendorId, x\.ReferenceType, x\.ReferenceKey \}\)\.IsUnique\(\)/);
});

test('phase 19 SQL upgrade backfills vendor ledger and includes a rollback script', async () => {
  const upgrade = await read('../database/phase19-upgrade.sql');
  const rollback = await read('../database/phase19-rollback.sql');
  assert.match(upgrade, /VendorOrderGroups/);
  assert.match(upgrade, /VendorLedgerEntries/);
  assert.match(upgrade, /VendorInventories/);
  assert.match(upgrade, /N'Delivered'/);
  assert.match(rollback, /DROP TABLE dbo\.VendorLedgerEntries/);
});

test('phase 19 seller portal exposes wallet ledger, payout requests and warehouse inventory controls', async () => {
  const page = await read('../src/app/pages/vendor-portal.component.ts');
  assert.match(page, /api\/vendors\/finance\/ledger/);
  assert.match(page, /api\/vendors\/finance\/payouts/);
  assert.match(page, /api\/vendors\/warehouses/);
  assert.match(page, /api\/vendors\/inventory/);
});

test('phase 19 admin seller page exposes payout review and finance summary', async () => {
  const page = await read('../src/app/pages/admin-vendors.component.ts');
  assert.match(page, /api\/admin\/vendor-finance\/summary/);
  assert.match(page, /approvePayout/);
  assert.match(page, /rejectPayout/);
  assert.match(page, /markPayoutPaid/);
});

test('admin marketplace finance exposes vendor order group reconciliation and vendor ledger reads', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorFinanceController.cs');
  assert.match(source, /HttpGet\("order-groups"\)/);
  assert.match(source, /HttpGet\("vendors\/\{vendorId:int\}\/ledger"\)/);
  assert.match(source, /CommissionAmount/);
  assert.match(source, /CreditedAtUtc/);
});

test('phase 20 vendor shipments are isolated by vendor and delivery is confirmed by admin before credit', async () => {
  const vendor = await read('../backend/src/Roshan.Store.Api/Controllers/VendorOperationsController.cs');
  const admin = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorOperationsController.cs');
  assert.match(vendor, /x\.VendorOrderGroup!\.VendorId == vendor\.Id/);
  assert.match(vendor, /group\.Status = "DeliveryReported"/);
  assert.match(admin, /confirm-delivery/);
  assert.match(admin, /group\.CreditedAtUtc is null/);
  assert.match(admin, /ReferenceType = "VendorOrderGroup"/);
});

test('phase 20 return cases are customer-scoped and require delivered vendor groups', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/CustomerVendorReturnsController.cs');
  assert.match(source, /x\.CustomerId == customerId/);
  assert.match(source, /x\.Order!\.CustomerId == CustomerId/);
  assert.match(source, /group\.Status != "Delivered"/);
});

test('phase 20 KYC review is admin-only and vendor operations are role-protected', async () => {
  const vendor = await read('../backend/src/Roshan.Store.Api/Controllers/VendorOperationsController.cs');
  const admin = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorOperationsController.cs');
  assert.match(vendor, /Authorize\(Roles = "Vendor"\)/);
  assert.match(vendor, /api\/vendors\/operations/);
  assert.match(admin, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(admin, /api\/admin\/vendor-operations/);
});

test('phase 20 SQL upgrade creates shipment, KYC, return and shipping allocation schema', async () => {
  const sql = await read('../database/phase20-upgrade.sql');
  assert.match(sql, /CREATE TABLE dbo\.VendorShipments/);
  assert.match(sql, /CREATE TABLE dbo\.VendorKycProfiles/);
  assert.match(sql, /CREATE TABLE dbo\.VendorReturnCases/);
  assert.match(sql, /ShippingAmount/);
});

test('phase 20 admin vendor page exposes shipment confirmation, returns and KYC review', async () => {
  const source = await read('../src/app/pages/admin-vendors.component.ts');
  assert.match(source, /confirm-delivery/);
  assert.match(source, /vendor-operations\/returns/);
  assert.match(source, /vendor-operations\/kyc/);
  assert.match(source, /درخواست‌های مرجوعی/);
});

test('phase 20 seller portal exposes independent shipment tracking and KYC submission', async () => {
  const source = await read('../src/app/pages/vendor-portal.component.ts');
  assert.match(source, /operations\/shipments/);
  assert.match(source, /operations\/kyc/);
  assert.match(source, /ارسال مستقل سفارش‌ها/);
});

test('phase 21 customer refund requests are authenticated, order-scoped and capped by successful payment', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/CustomerRefundsController.cs');
  assert.match(source, /Authorize/);
  assert.match(source, /x\.Id == request\.OrderId && x\.CustomerId == CustomerId/);
  assert.match(source, /Status == "Succeeded"/);
  assert.match(source, /request\.Amount \+ alreadyRequested > successfulPayment\.Amount/);
  assert.match(source, /IsolationLevel\.Serializable/);
});

test('phase 21 refund status cannot be marked refunded without a provider reference after approval', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminFinancialOperationsController.cs');
  assert.match(source, /refund\.Status != "Approved"/);
  assert.match(source, /ProviderRefundReference/);
  assert.match(source, /Status = "Refunded"/);
  assert.match(source, /این عملیات انتقال وجه انجام نمی‌دهد/);
});

test('phase 21 reconciliation prevents duplicate statement rows and exact-matches incoming payments only', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminFinancialOperationsController.cs');
  const model = await read('../backend/src/Roshan.Store.Api/Data/RoshanDbContext.cs');
  assert.match(source, /record\.Direction == "Incoming"/);
  assert.match(source, /x\.ProviderReference == record\.TransactionReference/);
  assert.match(source, /x\.Amount == record\.Amount && x\.Currency == record\.Currency/);
  assert.match(model, /StatementReference, x\.TransactionReference/);
});

test('phase 21 finance operations are admin-only and expose refunds and reconciliation', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminFinancialOperationsController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /Route\("api\/admin\/finance-operations"\)/);
  assert.match(source, /reconciliation/);
  assert.match(source, /refunds/);
});

test('phase 21 migration creates refund and reconciliation tables with unique references', async () => {
  const sql = await read('../database/phase21-upgrade.sql');
  assert.match(sql, /CREATE TABLE dbo\.RefundRequests/);
  assert.match(sql, /CREATE TABLE dbo\.FinancialReconciliationRecords/);
  assert.match(sql, /IX_RefundRequests_ProviderRefundReference/);
  assert.match(sql, /IX_FinancialRecon_Provider_Statement_Transaction/);
});


test('phase 21 Angular financial operations page is routed behind admin guard and calls finance APIs', async () => {
  const routes = await read('../src/app/app.routes.ts');
  const page = await read('../src/app/pages/admin-finance.component.ts');
  const admin = await read('../src/app/pages/admin.component.ts');
  assert.match(routes, /path:'admin\/finance',component:AdminFinanceComponent,canActivate:\[adminGuard\]/);
  assert.match(page, /api\/admin\/finance-operations\/refunds/);
  assert.match(page, /api\/admin\/finance-operations\/reconciliation/);
  assert.match(admin, /routerLink="\/admin\/finance"/);
});

test('phase 22 double-entry accounting entities and constraints are registered', async () => {
  const entities = await read('../backend/src/Roshan.Store.Api/Models/Entities.cs');
  const context = await read('../backend/src/Roshan.Store.Api/Data/RoshanDbContext.cs');
  assert.match(entities, /class ChartOfAccount/);
  assert.match(entities, /class JournalEntry/);
  assert.match(entities, /class JournalLine/);
  assert.match(context, /HasIndex\(x => x\.IdempotencyKey\)\.IsUnique\(\)/);
  assert.match(context, /HasPrecision\(18, 2\)/);
});

test('phase 22 journals require admin, balanced lines and idempotency', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminAccountingController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /debit != credit/);
  assert.match(source, /IdempotencyKey/);
  assert.match(source, /Status = "Posted"/);
});

test('phase 22 financial statements use posted journal lines only', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminAccountingController.cs');
  assert.match(source, /JournalLines\.AsNoTracking\(\)\.Where\(x => x\.JournalEntry!\.Status == "Posted"\)/);
  assert.match(source, /trial-balance/);
  assert.match(source, /income-statement/);
  assert.match(source, /balance-sheet/);
});

test('phase 22 SQL upgrade creates chart of accounts and journal tables', async () => {
  const sql = await read('../database/phase22-upgrade.sql');
  assert.match(sql, /CREATE TABLE dbo\.ChartOfAccounts/);
  assert.match(sql, /CREATE TABLE dbo\.JournalEntries/);
  assert.match(sql, /CREATE TABLE dbo\.JournalLines/);
  assert.match(sql, /CK_JournalLines_OneSide/);
  assert.match(sql, /IX_JournalEntries_IdempotencyKey/);
});

test('phase 22 accounting UI is admin-guarded and linked from admin navigation', async () => {
  const routes = await read('../src/app/app.routes.ts');
  const page = await read('../src/app/pages/admin-accounting.component.ts');
  const admin = await read('../src/app/pages/admin.component.ts');
  assert.match(routes, /path:'admin\/accounting',component:AdminAccountingComponent,canActivate:\[adminGuard\]/);
  assert.match(page, /api\/admin\/accounting\/journal-entries/);
  assert.match(page, /تراز آزمایشی/);
  assert.match(admin, /routerLink="\/admin\/accounting"/);
});

test('phase 23 accounting posting is idempotent and uses explicit operational source keys', async () => {
  const service = await read('../backend/src/Roshan.Store.Api/Services/AccountingPostingService.cs');
  assert.match(service, /payment:\{item\.Id\}/);
  assert.match(service, /vendor-delivery:\{group\.Id\}/);
  assert.match(service, /vendor-payout:\{payout\.Id\}/);
  assert.match(service, /refund:\{refund\.Id\}/);
  assert.match(service, /ExistsAsync\(key, ct\)/);
});

test('phase 23 accounting posting requires an open fiscal period and balanced journal lines', async () => {
  const service = await read('../backend/src/Roshan.Store.Api/Services/AccountingPostingService.cs');
  assert.match(service, /IsOpenPeriodAsync/);
  assert.match(service, /decimal\.Round\(debit, 2\) != decimal\.Round\(credit, 2\)/);
  assert.match(service, /DeferredEvents/);
});

test('phase 23 fiscal periods prevent overlap and support controlled closing', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AccountingPeriodsController.cs');
  const context = await read('../backend/src/Roshan.Store.Api/Data/RoshanDbContext.cs');
  assert.match(source, /IsolationLevel\.Serializable/);
  assert.match(source, /start <= x\.EndsOn && end >= x\.StartsOn/);
  assert.match(source, /period\.Status = "Closed"/);
  assert.match(context, /DbSet<FiscalPeriod>/);
});

test('phase 23 blocks manual journals in closed periods', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminAccountingController.cs');
  assert.match(source, /Status == "Closed"/);
  assert.match(source, /ثبت سند در دوره مالی بسته‌شده مجاز نیست/);
});

test('phase 23 operational completion endpoints trigger accounting synchronization', async () => {
  const management = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  const payout = await read('../backend/src/Roshan.Store.Api/Controllers/AdminVendorFinanceController.cs');
  const refund = await read('../backend/src/Roshan.Store.Api/Controllers/AdminFinancialOperationsController.cs');
  assert.match(management, /posting\.SyncAsync/);
  assert.match(payout, /posting\.SyncAsync/);
  assert.match(refund, /posting\.SyncAsync/);
});

test('phase 23 admin accounting UI exposes fiscal periods and operational synchronization', async () => {
  const page = await read('../src/app/pages/admin-accounting.component.ts');
  assert.match(page, /api\/admin\/accounting\/periods/);
  assert.match(page, /sync-operational-events/);
  assert.match(page, /closePeriod/);
});

test('phase 23 SQL upgrade creates fiscal period controls', async () => {
  const sql = await read('../database/phase23-upgrade.sql');
  assert.match(sql, /CREATE TABLE dbo\.FiscalPeriods/);
  assert.match(sql, /CK_FiscalPeriods_Range/);
  assert.match(sql, /IX_FiscalPeriods_StartsOn_EndsOn/);
});

test('phase 23 Stimulsoft integration documents secured accounting data sources without claiming bundled runtime', async () => {
  const guide = await read('../reports/stimulsoft/PHASE23-INTEGRATION.md');
  assert.match(guide, /trial-balance/);
  assert.match(guide, /income-statement/);
  assert.match(guide, /runtime and `\.mrt` templates are not bundled/i);
});


test('phase 23 accounting bridge defers events with currency mismatch instead of silently converting', async () => {
  const service = await read('../backend/src/Roshan.Store.Api/Services/AccountingPostingService.cs');
  const model = await read('../backend/src/Roshan.Store.Api/Models/Entities.cs');
  assert.match(service, /item\.Currency, "TOMAN"/);
  assert.match(service, /refund\.Currency, "TOMAN"/);
  assert.match(service, /DeferredEvents/);
  assert.match(model, /Currency \{ get; set; \} = "TOMAN"/);
});

test('phase 23 SQL migration expands currency columns and retains existing historical values', async () => {
  const sql = await read('../database/phase23-upgrade.sql');
  assert.match(sql, /ALTER COLUMN Currency nvarchar\(5\) NOT NULL/);
  assert.match(sql, /DF_RefundRequests_Currency/);
  assert.match(sql, /DF_FinancialRecon_Currency/);
});

test('phase 24 supply-chain API is admin-only and exposes warehouse, supplier and purchase workflows', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /Route\("api\/admin\/supply-chain"\)/);
  assert.match(source, /purchase-orders/);
  assert.match(source, /IsolationLevel\.Serializable/);
});

test('phase 24 purchase receipt creates stock lots and idempotent inventory movements', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  assert.match(source, /InventoryLots\.Add/);
  assert.match(source, /InventoryTransactions\.Add/);
  assert.match(source, /po-receive:/);
  assert.match(source, /WarehouseStocks/);
});

test('phase 24 inventory transfers preserve FIFO cost layers and prevent negative stock', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  assert.match(source, /OrderBy\(x => x\.ReceivedAtUtc\)/);
  assert.match(source, /from\.Quantity < request\.Quantity/);
  assert.match(source, /TransferOut/);
  assert.match(source, /TransferIn/);
});

test('phase 24 checkout consumes FIFO cost layers for centrally warehouse-managed products', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/OrderService.cs');
  assert.match(source, /CostOfGoodsSnapshot = costOfGoodsSnapshot/);
  assert.match(source, /InventoryLots/);
  assert.match(source, /order-sale:/);
  assert.match(source, /warehouseTotal/);
});

test('phase 24 order cancellation restores warehouse stock and cost lots', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  assert.match(source, /OrderCancellation/);
  assert.match(source, /CostOfGoodsSnapshot \/ line\.Quantity/);
  assert.match(source, /InventoryLots\.Add/);
});

test('phase 24 delivered inventory-managed orders post cost of goods sold idempotently', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Services/AccountingPostingService.cs');
  assert.match(source, /inventory-cogs:\{order\.Id\}/);
  assert.match(source, /InventoryCostOfGoods/);
  assert.match(source, /accounts\["5000"\]/);
  assert.match(source, /accounts\["1300"\]/);
});

test('phase 24 admin supply-chain workspace is guarded and linked in routes', async () => {
  const routes = await read('../src/app/app.routes.ts');
  const page = await read('../src/app/pages/admin-supply-chain.component.ts');
  const admin = await read('../src/app/pages/admin.component.ts');
  assert.match(routes, /path:'admin\/supply-chain',component:AdminSupplyChainComponent,canActivate:\[adminGuard\]/);
  assert.match(page, /api\/admin\/supply-chain\/purchase-orders/);
  assert.match(page, /WeightedAverage/);
  assert.match(admin, /routerLink="\/admin\/supply-chain"/);
});

test('phase 24 SQL upgrade defines constrained warehouse, supplier, purchase and lot tables', async () => {
  const sql = await read('../database/phase24-upgrade.sql');
  for (const table of ['StoreWarehouses','Suppliers','PurchaseOrders','PurchaseOrderLines','WarehouseStocks','InventoryLots','InventoryTransactions'])
    assert.match(sql, new RegExp(`CREATE TABLE dbo\\.${table}`));
  assert.match(sql, /CostOfGoodsSnapshot/);
  assert.match(sql, /IX_InventoryTransactions_IdempotencyKey/);
});

test('phase 24 rollback removes only phase 24 schema additions', async () => {
  const sql = await read('../database/phase24-rollback.sql');
  assert.match(sql, /DROP TABLE IF EXISTS dbo\.InventoryTransactions/);
  assert.match(sql, /DROP COLUMN CostOfGoodsSnapshot/);
});


test('phase 24 opening balance requires matching catalog quantity and a cost layer', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  assert.match(source, /opening-balances/);
  assert.match(source, /product\.StockQuantity != request\.Quantity/);
  assert.match(source, /opening:\{warehouse\.Id\}:\{product\.Id\}/);
});

test('phase 24 prevents central purchase orders from corrupting vendor inventory and protects managed stock edits', async () => {
  const supply = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  const admin = await read('../backend/src/Roshan.Store.Api/Controllers/AdminManagementController.cs');
  assert.match(supply, /x\.VendorId == null/);
  assert.match(admin, /موجودی این محصول تحت کنترل انبار است/);
});


test('phase 24 deferred purchase receipt journals can be synchronized from the admin UI', async () => {
  const api = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  const page = await read('../src/app/pages/admin-supply-chain.component.ts');
  assert.match(api, /sync-purchase-receipts/);
  assert.match(api, /purchase-receipt-sync:\{order\.Id\}/);
  assert.match(page, /syncPurchaseReceipts\(\)/);
});


test('phase 24 warehouse transfers preserve the original FIFO receipt date on moved cost layers', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  assert.match(source, /ReceivedAtUtc = lot\.ReceivedAtUtc/);
});


test('phase 24 stock adjustments are transactional, lot-aware and protected from the legacy direct stock editor', async () => {
  const supply = await read('../backend/src/Roshan.Store.Api/Controllers/AdminSupplyChainController.cs');
  const legacy = await read('../backend/src/Roshan.Store.Api/Controllers/AdminOperationsController.cs');
  assert.match(supply, /inventory\/adjust/);
  assert.match(supply, /AdjustmentIn/);
  assert.match(supply, /AdjustmentOut/);
  assert.match(legacy, /تحت کنترل انبار چندمکانی/);
});


test('phase 24 admin UI exposes warehouse transfers with separate source and destination warehouses', async () => {
  const page = await read('../src/app/pages/admin-supply-chain.component.ts');
  assert.match(page, /transferStock\(\)/);
  assert.match(page, /fromWarehouseId/);
  assert.match(page, /toWarehouseId/);
});


test('phase 25 CRM endpoints are admin-protected and calculate RFM customer segments from delivered orders', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminCrmController.cs');
  assert.match(source, /Authorize\(Policy = "AdminOnly"\)/);
  assert.match(source, /Frequency = db\.Orders\.Count/);
  assert.match(source, /Monetary = db\.Orders/);
  assert.match(source, /Champions/);
  assert.match(source, /AtRisk/);
});

test('phase 25 CRM notes are scoped to a real customer and bounded in length', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminCrmController.cs');
  assert.match(source, /customers\/{customerId:int}\/notes/);
  assert.match(source, /body\.Length is < 3 or > 2000/);
  assert.match(source, /CustomerCrmNotes\.Add/);
});

test('phase 25 abandoned cart snapshot is authenticated and prices products on the server', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/CustomerCartController.cs');
  assert.match(source, /Authorize/);
  assert.match(source, /ClaimTypes\.NameIdentifier/);
  assert.match(source, /db\.Products\.AsNoTracking\(\)/);
  assert.match(source, /EstimatedTotal = total/);
});

test('phase 25 marketing reminder queue requires active consent and is idempotent', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminCrmController.cs');
  assert.match(source, /NewsletterSubscribers\.AnyAsync/);
  assert.match(source, /abandoned-cart:\{cart\.Id\}:reminder:v1/);
  assert.match(source, /MarketingMessageOutbox\.AnyAsync/);
  assert.match(source, /PendingProvider/);
});

test('phase 25 message outbox does not claim delivery without an external provider', async () => {
  const source = await read('../backend/src/Roshan.Store.Api/Controllers/AdminCrmController.cs');
  assert.match(source, /ارسال واقعی نیازمند اتصال ارائه‌دهنده ایمیل است/);
  assert.match(source, /message-outbox/);
});

test('phase 25 Angular CRM page is admin-guarded and linked from the admin dashboard', async () => {
  const routes = await read('../src/app/app.routes.ts');
  const admin = await read('../src/app/pages/admin.component.ts');
  const page = await read('../src/app/pages/admin-crm.component.ts');
  assert.match(routes, /path:'admin\/crm',component:AdminCrmComponent,canActivate:\[adminGuard\]/);
  assert.match(admin, /routerLink="\/admin\/crm"/);
  assert.match(page, /RFM/);
});

test('phase 25 cart service synchronizes authenticated cart changes with the API', async () => {
  const source = await read('../src/app/core/cart.service.ts');
  assert.match(source, /api\/customer-experience\/cart-snapshot/);
  assert.match(source, /auth\.isAuthenticated\(\)/);
  assert.match(source, /productId: line\.product\.id/);
});

test('phase 25 SQL upgrade creates CRM notes, abandoned carts and a unique marketing outbox', async () => {
  const sql = await read('../database/phase25-upgrade.sql');
  assert.match(sql, /CREATE TABLE dbo\.CustomerCrmNotes/);
  assert.match(sql, /CREATE TABLE dbo\.AbandonedCarts/);
  assert.match(sql, /CREATE TABLE dbo\.MarketingMessageOutbox/);
  assert.match(sql, /UNIQUE INDEX IX_MarketingMessageOutbox_IdempotencyKey/);
});
