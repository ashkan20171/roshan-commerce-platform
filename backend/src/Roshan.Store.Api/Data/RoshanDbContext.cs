using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Data;

public sealed class RoshanDbContext(DbContextOptions<RoshanDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<VendorOrderGroup> VendorOrderGroups => Set<VendorOrderGroup>();
    public DbSet<VendorShipment> VendorShipments => Set<VendorShipment>();
    public DbSet<VendorKycProfile> VendorKycProfiles => Set<VendorKycProfile>();
    public DbSet<VendorReturnCase> VendorReturnCases => Set<VendorReturnCase>();
    public DbSet<VendorLedgerEntry> VendorLedgerEntries => Set<VendorLedgerEntry>();
    public DbSet<VendorPayoutRequest> VendorPayoutRequests => Set<VendorPayoutRequest>();
    public DbSet<VendorWarehouse> VendorWarehouses => Set<VendorWarehouse>();
    public DbSet<VendorInventory> VendorInventories => Set<VendorInventory>();
    public DbSet<StoreWarehouse> StoreWarehouses => Set<StoreWarehouse>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<InventoryLot> InventoryLots => Set<InventoryLot>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<PaymentAttempt> PaymentAttempts => Set<PaymentAttempt>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();
    public DbSet<FinancialReconciliationRecord> FinancialReconciliationRecords => Set<FinancialReconciliationRecord>();
    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    public DbSet<FinanceEntry> FinanceEntries => Set<FinanceEntry>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
    public DbSet<CustomerNotification> CustomerNotifications => Set<CustomerNotification>();
    public DbSet<CustomerReferral> CustomerReferrals => Set<CustomerReferral>();
    public DbSet<MarketingCampaign> MarketingCampaigns => Set<MarketingCampaign>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<AssistantConversation> AssistantConversations => Set<AssistantConversation>();
    public DbSet<AssistantMessage> AssistantMessages => Set<AssistantMessage>();
    public DbSet<AssistantFeedback> AssistantFeedback => Set<AssistantFeedback>();
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();
    public DbSet<CustomerCrmNote> CustomerCrmNotes => Set<CustomerCrmNote>();
    public DbSet<AbandonedCart> AbandonedCarts => Set<AbandonedCart>();
    public DbSet<MarketingMessageOutbox> MarketingMessageOutbox => Set<MarketingMessageOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.ReferralCode).IsUnique().HasFilter("[ReferralCode] IS NOT NULL");
            e.Property(x => x.ReferralCode).HasMaxLength(24);
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Role).HasMaxLength(30).IsRequired();
        });
        modelBuilder.Entity<Category>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        });
        modelBuilder.Entity<Vendor>(e =>
        {
            e.HasIndex(x => x.CustomerId).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.StoreName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(140).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1500);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.CommissionRate).HasPrecision(5, 2);
            e.Property(x => x.AdminNote).HasMaxLength(500);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorOrderGroup>(e =>
        {
            e.HasIndex(x => new { x.OrderId, x.VendorId }).IsUnique();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.GrossAmount).HasPrecision(18, 2);
            e.Property(x => x.CommissionAmount).HasPrecision(18, 2);
            e.Property(x => x.NetAmount).HasPrecision(18, 2);
            e.Property(x => x.ShippingAmount).HasPrecision(18, 2);
            e.HasOne(x => x.Vendor).WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorShipment>(e =>
        {
            e.HasIndex(x => x.VendorOrderGroupId).IsUnique();
            e.HasIndex(x => x.TrackingNumber).IsUnique().HasFilter("[TrackingNumber] <> ''");
            e.Property(x => x.Provider).HasMaxLength(80).IsRequired();
            e.Property(x => x.TrackingNumber).HasMaxLength(120).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasOne(x => x.VendorOrderGroup).WithMany().HasForeignKey(x => x.VendorOrderGroupId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorKycProfile>(e =>
        {
            e.HasIndex(x => x.VendorId).IsUnique();
            e.Property(x => x.LegalName).HasMaxLength(160).IsRequired();
            e.Property(x => x.NationalOrBusinessId).HasMaxLength(80).IsRequired();
            e.Property(x => x.ContactPhone).HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.AdminNote).HasMaxLength(500);
            e.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorReturnCase>(e =>
        {
            e.HasIndex(x => new { x.VendorId, x.Status, x.CreatedAtUtc });
            e.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.ResolutionNote).HasMaxLength(1000);
            e.HasOne<VendorOrderGroup>().WithMany().HasForeignKey(x => x.VendorOrderGroupId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorLedgerEntry>(e =>
        {
            e.HasIndex(x => new { x.VendorId, x.ReferenceType, x.ReferenceKey }).IsUnique();
            e.Property(x => x.Type).HasMaxLength(32).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.ReferenceType).HasMaxLength(32).IsRequired();
            e.Property(x => x.ReferenceKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300).IsRequired();
            e.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorPayoutRequest>(e =>
        {
            e.HasIndex(x => new { x.VendorId, x.Status });
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.AdminNote).HasMaxLength(500);
            e.Property(x => x.PaymentReference).HasMaxLength(120);
            e.HasIndex(x => x.PaymentReference).IsUnique().HasFilter("[PaymentReference] IS NOT NULL");
            e.HasOne(x => x.Vendor).WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorWarehouse>(e =>
        {
            e.HasIndex(x => new { x.VendorId, x.Name }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Address).HasMaxLength(500).IsRequired();
            e.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VendorInventory>(e =>
        {
            e.HasIndex(x => new { x.WarehouseId, x.ProductId }).IsUnique();
            e.HasIndex(x => new { x.VendorId, x.ProductId });
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Product>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(180).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(200).IsRequired();
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.CompareAtPrice).HasPrecision(18, 2);
            e.Property(x => x.Description).HasMaxLength(3000);
            e.Property(x => x.VendorApprovalStatus).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.VendorId, x.VendorApprovalStatus });
            e.HasOne(x => x.Vendor).WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Order>(e =>
        {
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.Property(x => x.OrderNumber).HasMaxLength(32);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.ShippingCost).HasPrecision(18, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.CouponCode).HasMaxLength(40);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.ShippingProvider).HasMaxLength(80);
            e.Property(x => x.TrackingNumber).HasMaxLength(120);
            e.HasIndex(x => x.TrackingNumber).IsUnique().HasFilter("[TrackingNumber] IS NOT NULL");
            e.HasOne(x => x.Customer).WithMany(x => x.Orders).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Coupon>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.Property(x => x.DiscountType).HasMaxLength(20).IsRequired();
            e.Property(x => x.DiscountValue).HasPrecision(18, 2);
            e.Property(x => x.MinimumOrderAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<StockMovement>(e =>
        {
            e.Property(x => x.Reason).HasMaxLength(200).IsRequired();
            e.Property(x => x.Reference).HasMaxLength(100);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ReturnRequest>(e =>
        {
            e.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.AdminNote).HasMaxLength(1000);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ProductReview>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.ProductId, x.OrderId }).IsUnique();
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PaymentAttempt>(e =>
        {
            e.HasIndex(x => x.AttemptKey).IsUnique();
            e.HasIndex(x => new { x.OrderId, x.CreatedAtUtc });
            e.Property(x => x.Provider).HasMaxLength(40).IsRequired();
            e.Property(x => x.ProviderReference).HasMaxLength(160);
            e.Property(x => x.Status).HasMaxLength(40).IsRequired();
            e.Property(x => x.AttemptKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(5).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RefundRequest>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
            e.HasIndex(x => new { x.OrderId, x.Status });
            e.HasIndex(x => x.ProviderRefundReference).IsUnique().HasFilter("[ProviderRefundReference] IS NOT NULL");
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(5).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.AdminNote).HasMaxLength(1000);
            e.Property(x => x.ProviderRefundReference).HasMaxLength(160);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PaymentAttempt).WithMany().HasForeignKey(x => x.PaymentAttemptId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FinancialReconciliationRecord>(e =>
        {
            e.HasIndex(x => new { x.Provider, x.StatementReference, x.TransactionReference }).IsUnique();
            e.HasIndex(x => new { x.Status, x.CreatedAtUtc });
            e.Property(x => x.Provider).HasMaxLength(80).IsRequired();
            e.Property(x => x.StatementReference).HasMaxLength(120).IsRequired();
            e.Property(x => x.TransactionReference).HasMaxLength(160).IsRequired();
            e.Property(x => x.Direction).HasMaxLength(12).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(5).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasOne(x => x.PaymentAttempt).WithMany().HasForeignKey(x => x.PaymentAttemptId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<StoreWarehouse>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(24).IsRequired();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Address).HasMaxLength(500).IsRequired();
        });
        modelBuilder.Entity<Supplier>(e =>
        {
            e.HasIndex(x => x.Name);
            e.Property(x => x.Name).HasMaxLength(180).IsRequired();
            e.Property(x => x.EconomicCode).HasMaxLength(32);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Address).HasMaxLength(500).IsRequired();
        });
        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.Number).HasMaxLength(40).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(5).IsRequired();
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.ReceivedTotal).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PurchaseOrderLine>(e =>
        {
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
            e.Property(x => x.LineTotal).HasPrecision(18, 2);
            e.HasOne(x => x.PurchaseOrder).WithMany(x => x.Lines).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<WarehouseStock>(e =>
        {
            e.HasIndex(x => new { x.WarehouseId, x.ProductId }).IsUnique();
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<InventoryLot>(e =>
        {
            e.HasIndex(x => new { x.WarehouseId, x.ProductId, x.ReceivedAtUtc });
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
        });
        modelBuilder.Entity<InventoryTransaction>(e =>
        {
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasIndex(x => new { x.WarehouseId, x.ProductId, x.CreatedAtUtc });
            e.Property(x => x.Type).HasMaxLength(24).IsRequired();
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
            e.Property(x => x.ReferenceType).HasMaxLength(32).IsRequired();
            e.Property(x => x.ReferenceKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.IdempotencyKey).HasMaxLength(120).IsRequired();
        });
        modelBuilder.Entity<ChartOfAccount>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.Property(x => x.Name).HasMaxLength(160).IsRequired();
            e.Property(x => x.AccountType).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.ParentAccount).WithMany().HasForeignKey(x => x.ParentAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<JournalEntry>(e =>
        {
            e.HasIndex(x => x.EntryNumber).IsUnique();
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasIndex(x => new { x.Status, x.EntryDate });
            e.Property(x => x.EntryNumber).HasMaxLength(32).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.SourceType).HasMaxLength(40).IsRequired();
            e.Property(x => x.SourceReference).HasMaxLength(120).IsRequired();
            e.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(254).IsRequired();
        });
        modelBuilder.Entity<OrderItem>(e => e.Property(x => x.CostOfGoodsSnapshot).HasPrecision(18, 2));
        modelBuilder.Entity<JournalLine>(e =>
        {
            e.Property(x => x.Debit).HasPrecision(18, 2);
            e.Property(x => x.Credit).HasPrecision(18, 2);
            e.Property(x => x.Memo).HasMaxLength(300);
            e.HasOne(x => x.JournalEntry).WithMany(x => x.Lines).HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FiscalPeriod>(e =>
        {
            e.HasIndex(x => new { x.StartsOn, x.EndsOn }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.ClosedBy).HasMaxLength(254);
        });
        modelBuilder.Entity<AdminAuditLog>(e =>
        {
            e.HasIndex(x => x.CreatedAtUtc);
            e.Property(x => x.ActorEmail).HasMaxLength(254);
            e.Property(x => x.Action).HasMaxLength(12);
            e.Property(x => x.Resource).HasMaxLength(300);
        });

        modelBuilder.Entity<LoyaltyTransaction>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
            e.HasIndex(x => new { x.OrderId, x.Type }).IsUnique().HasFilter("[OrderId] IS NOT NULL");
            e.Property(x => x.Type).HasMaxLength(30).IsRequired();
            e.Property(x => x.Description).HasMaxLength(240).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FinanceEntry>(e =>
        {
            e.HasIndex(x => x.CreatedAtUtc);
            e.Property(x => x.EntryType).HasMaxLength(12).IsRequired();
            e.Property(x => x.Category).HasMaxLength(60).IsRequired();
            e.Property(x => x.Description).HasMaxLength(240).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Reference).HasMaxLength(100);
            e.Property(x => x.CreatedBy).HasMaxLength(254);
        });


        modelBuilder.Entity<WalletTransaction>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
            e.HasIndex(x => x.Reference).IsUnique();
            e.Property(x => x.Type).HasMaxLength(30).IsRequired();
            e.Property(x => x.Description).HasMaxLength(240).IsRequired();
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SupportTicket>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.UpdatedAtUtc });
            e.Property(x => x.Subject).HasMaxLength(140).IsRequired();
            e.Property(x => x.Category).HasMaxLength(40).IsRequired();
            e.Property(x => x.Priority).HasMaxLength(20).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SupportMessage>(e =>
        {
            e.HasIndex(x => new { x.TicketId, x.CreatedAtUtc });
            e.Property(x => x.SenderRole).HasMaxLength(20).IsRequired();
            e.Property(x => x.Body).HasMaxLength(3000).IsRequired();
            e.HasOne(x => x.Ticket).WithMany(x => x.Messages).HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CustomerNotification>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.IsRead, x.CreatedAtUtc });
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Body).HasMaxLength(500).IsRequired();
            e.Property(x => x.Type).HasMaxLength(24).IsRequired();
            e.Property(x => x.Link).HasMaxLength(240);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CustomerReferral>(e =>
        {
            e.HasIndex(x => x.Code);
            e.HasIndex(x => x.ReferredCustomerId).IsUnique();
            e.Property(x => x.Code).HasMaxLength(24).IsRequired();
            e.Property(x => x.Status).HasMaxLength(32).IsRequired();
            e.HasOne(x => x.Referrer).WithMany().HasForeignKey(x => x.ReferrerCustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Referred).WithMany().HasForeignKey(x => x.ReferredCustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(x => x.ProductName).HasMaxLength(180);
            e.Property(x => x.CommissionRateSnapshot).HasPrecision(5, 2);
            e.Property(x => x.VendorNetAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.VendorId, x.OrderId });
            e.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.LineDiscountAmount).HasPrecision(18, 2);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CustomerCrmNote>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
            e.Property(x => x.Category).HasMaxLength(32).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(254).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AbandonedCart>(e =>
        {
            e.HasIndex(x => x.CustomerId).IsUnique();
            e.HasIndex(x => new { x.Status, x.LastActivityAtUtc });
            e.Property(x => x.ItemsJson).HasMaxLength(12000).IsRequired();
            e.Property(x => x.EstimatedTotal).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(5).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MarketingMessageOutbox>(e =>
        {
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasIndex(x => new { x.Status, x.CreatedAtUtc });
            e.Property(x => x.Channel).HasMaxLength(12).IsRequired();
            e.Property(x => x.Template).HasMaxLength(40).IsRequired();
            e.Property(x => x.Destination).HasMaxLength(254).IsRequired();
            e.Property(x => x.PayloadJson).HasMaxLength(4000).IsRequired();
            e.Property(x => x.IdempotencyKey).HasMaxLength(120).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NewsletterSubscriber>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.Property(x => x.ConsentSource).HasMaxLength(40).IsRequired();
        });

        modelBuilder.Entity<MarketingCampaign>(e =>
        {
            e.HasIndex(x => new { x.IsActive, x.StartsAtUtc, x.EndsAtUtc });
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Subtitle).HasMaxLength(180);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.ImageUrl).HasMaxLength(500);
            e.Property(x => x.CouponCode).HasMaxLength(40);
            e.Property(x => x.CallToAction).HasMaxLength(60);
            e.Property(x => x.TargetUrl).HasMaxLength(240);
        });


        modelBuilder.Entity<AssistantConversation>(e =>
        {
            e.HasIndex(x => new { x.CustomerId, x.UpdatedAtUtc });
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AssistantMessage>(e =>
        {
            e.HasIndex(x => new { x.ConversationId, x.CreatedAtUtc });
            e.Property(x => x.Role).HasMaxLength(20).IsRequired();
            e.Property(x => x.Content).HasMaxLength(5000).IsRequired();
            e.Property(x => x.Engine).HasMaxLength(50).IsRequired();
            e.HasOne(x => x.Conversation).WithMany(x => x.Messages).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<AssistantFeedback>(e =>
        {
            e.HasIndex(x => new { x.MessageId, x.CustomerId }).IsUnique();
            e.Property(x => x.Comment).HasMaxLength(500);
            e.HasOne(x => x.Message).WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<KnowledgeArticle>(e =>
        {
            e.HasIndex(x => new { x.IsPublished, x.Category });
            e.Property(x => x.Title).HasMaxLength(180).IsRequired();
            e.Property(x => x.Category).HasMaxLength(50).IsRequired();
            e.Property(x => x.Content).HasMaxLength(12000).IsRequired();
        });
        modelBuilder.Entity<AiUsageLog>(e =>
        {
            e.HasIndex(x => x.CreatedAtUtc);
            e.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
            e.Property(x => x.Provider).HasMaxLength(60).IsRequired();
            e.Property(x => x.Model).HasMaxLength(100).IsRequired();
            e.Property(x => x.AgentName).HasMaxLength(40).IsRequired();
            e.Property(x => x.EstimatedCostUsd).HasPrecision(18, 8);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
