namespace Roshan.Store.Api.Models;

public sealed class Customer
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Customer";
    public string? ReferralCode { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public sealed class Product
{
    public int Id { get; set; }
    public int? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public string VendorApprovalStatus { get; set; } = "Approved";
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public string Tone { get; set; } = "";
    public string? ImageUrl { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

public sealed class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "PendingPayment";
    public string RecipientName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string ShippingAddress { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? CouponCode { get; set; }
    public decimal Total { get; set; }
    public string? ShippingProvider { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime? ShippedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public sealed class OrderItem
{
    public int Id { get; set; }
    public int? VendorId { get; set; }
    public decimal CommissionRateSnapshot { get; set; }
    public decimal VendorNetAmount { get; set; }
    public decimal CostOfGoodsSnapshot { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public decimal LineDiscountAmount { get; set; }
    public int Quantity { get; set; }
}


public sealed class Coupon
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string DiscountType { get; set; } = "Percent";
    public decimal DiscountValue { get; set; }
    public decimal? MinimumOrderAmount { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int QuantityChange { get; set; }
    public int BalanceAfter { get; set; }
    public string Reason { get; set; } = "";
    public string? Reference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ReturnRequest
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AdminNote { get; set; }
}


public sealed class ProductReview
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int Rating { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsApproved { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class PaymentAttempt
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Provider { get; set; } = "Unconfigured";
    public string? ProviderReference { get; set; }
    public string Status { get; set; } = "ProviderNotConfigured";
    public string AttemptKey { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "TOMAN";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AdminAuditLog
{
    public long Id { get; set; }
    public int? ActorCustomerId { get; set; }
    public string ActorEmail { get; set; } = "";
    public string Action { get; set; } = "";
    public string Resource { get; set; } = "";
    public int StatusCode { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class LoyaltyTransaction
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int? OrderId { get; set; }
    public Order? Order { get; set; }
    public int PointsDelta { get; set; }
    public string Type { get; set; } = "Adjustment";
    public string Description { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceEntry
{
    public long Id { get; set; }
    public string EntryType { get; set; } = "Expense";
    public string Category { get; set; } = "General";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public string? Reference { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WalletTransaction
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public long AmountDelta { get; set; }
    public string Type { get; set; } = "Adjustment";
    public string Description { get; set; } = "";
    public string Reference { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class RefundRequest
{
    public long Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int? PaymentAttemptId { get; set; }
    public PaymentAttempt? PaymentAttempt { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "TOMAN";
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public string? AdminNote { get; set; }
    public string? ProviderRefundReference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? RefundedAtUtc { get; set; }
}

public sealed class FinancialReconciliationRecord
{
    public long Id { get; set; }
    public string Provider { get; set; } = "Manual";
    public string StatementReference { get; set; } = "";
    public string TransactionReference { get; set; } = "";
    public string Direction { get; set; } = "Incoming";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "TOMAN";
    public string Status { get; set; } = "Unmatched";
    public int? PaymentAttemptId { get; set; }
    public PaymentAttempt? PaymentAttempt { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? MatchedAtUtc { get; set; }
}

public sealed class SupportTicket
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Subject { get; set; } = "";
    public string Category { get; set; } = "General";
    public string Priority { get; set; } = "Normal";
    public string Status { get; set; } = "Open";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SupportMessage> Messages { get; set; } = new List<SupportMessage>();
}

public sealed class SupportMessage
{
    public long Id { get; set; }
    public long TicketId { get; set; }
    public SupportTicket? Ticket { get; set; }
    public int? SenderCustomerId { get; set; }
    public string SenderRole { get; set; } = "Customer";
    public string Body { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CustomerNotification
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Type { get; set; } = "Info";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CustomerReferral
{
    public long Id { get; set; }
    public int ReferrerCustomerId { get; set; }
    public Customer? Referrer { get; set; }
    public int ReferredCustomerId { get; set; }
    public Customer? Referred { get; set; }
    public string Code { get; set; } = "";
    public string Status { get; set; } = "PendingQualification";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class MarketingCampaign
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Description { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string? CouponCode { get; set; }
    public string CallToAction { get; set; } = "مشاهده محصولات";
    public string TargetUrl { get; set; } = "/products";
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class NewsletterSubscriber
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    public string ConsentSource { get; set; } = "WebsiteFooter";
    public bool IsActive { get; set; } = true;
    public DateTime ConsentedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UnsubscribedAtUtc { get; set; }
}


public sealed class AssistantConversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Title { get; set; } = "گفت‌وگوی جدید";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<AssistantMessage> Messages { get; set; } = new List<AssistantMessage>();
}

public sealed class AssistantMessage
{
    public long Id { get; set; }
    public Guid ConversationId { get; set; }
    public AssistantConversation? Conversation { get; set; }
    public string Role { get; set; } = "user";
    public string Content { get; set; } = "";
    public string Engine { get; set; } = "catalog-rules-v2";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AssistantFeedback
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public long MessageId { get; set; }
    public AssistantMessage? Message { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class KnowledgeArticle
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "FAQ";
    public string Content { get; set; } = "";
    public string? EmbeddingJson { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AiUsageLog
{
    public long Id { get; set; }
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? ConversationId { get; set; }
    public string Provider { get; set; } = "catalog-fallback";
    public string Model { get; set; } = "rules";
    public int PromptCharacters { get; set; }
    public int ContextChunks { get; set; }
    public long DurationMs { get; set; }
    public bool Succeeded { get; set; }
    public string AgentName { get; set; } = "support";
    public int EstimatedInputTokens { get; set; }
    public int EstimatedOutputTokens { get; set; }
    public decimal EstimatedCostUsd { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class Vendor
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string StoreName { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public decimal CommissionRate { get; set; } = 10m;
    public string? AdminNote { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
}


public sealed class VendorOrderGroup
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public string Status { get; set; } = "PendingPayment";
    public decimal GrossAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CreditedAtUtc { get; set; }
}


public sealed class VendorShipment
{
    public long Id { get; set; }
    public int VendorOrderGroupId { get; set; }
    public VendorOrderGroup? VendorOrderGroup { get; set; }
    public string Provider { get; set; } = "Manual";
    public string TrackingNumber { get; set; } = "";
    public string Status { get; set; } = "Preparing";
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ShippedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
}

public sealed class VendorKycProfile
{
    public long Id { get; set; }
    public int VendorId { get; set; }
    public string LegalName { get; set; } = "";
    public string NationalOrBusinessId { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public string? AdminNote { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
}

public sealed class VendorReturnCase
{
    public long Id { get; set; }
    public int VendorOrderGroupId { get; set; }
    public int VendorId { get; set; }
    public int CustomerId { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public string? ResolutionNote { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
}

public sealed class VendorLedgerEntry
{
    public long Id { get; set; }
    public int VendorId { get; set; }
    public string Type { get; set; } = "OrderCredit";
    public decimal Amount { get; set; }
    public string ReferenceType { get; set; } = "Order";
    public string ReferenceKey { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class VendorPayoutRequest
{
    public long Id { get; set; }
    public int VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending";
    public string? AdminNote { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
}

public sealed class VendorWarehouse
{
    public int Id { get; set; }
    public int VendorId { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class VendorInventory
{
    public int Id { get; set; }
    public int VendorId { get; set; }
    public int WarehouseId { get; set; }
    public VendorWarehouse? Warehouse { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}



public sealed class StoreWarehouse
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? EconomicCode { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PurchaseOrder
{
    public long Id { get; set; }
    public string Number { get; set; } = "";
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public int WarehouseId { get; set; }
    public StoreWarehouse? Warehouse { get; set; }
    public string Status { get; set; } = "Draft";
    public string Currency { get; set; } = "TOMAN";
    public decimal Subtotal { get; set; }
    public decimal ReceivedTotal { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReceivedAtUtc { get; set; }
    public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
}

public sealed class PurchaseOrderLine
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class WarehouseStock
{
    public long Id { get; set; }
    public int WarehouseId { get; set; }
    public StoreWarehouse? Warehouse { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class InventoryLot
{
    public long Id { get; set; }
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public long? PurchaseOrderLineId { get; set; }
    public int OriginalQuantity { get; set; }
    public int RemainingQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class InventoryTransaction
{
    public long Id { get; set; }
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public string Type { get; set; } = "Receipt";
    public int QuantityDelta { get; set; }
    public int BalanceAfter { get; set; }
    public decimal UnitCost { get; set; }
    public string ReferenceType { get; set; } = "Manual";
    public string ReferenceKey { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ChartOfAccount
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string AccountType { get; set; } = "Asset";
    public int? ParentAccountId { get; set; }
    public ChartOfAccount? ParentAccount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class JournalEntry
{
    public long Id { get; set; }
    public string EntryNumber { get; set; } = "";
    public DateTime EntryDate { get; set; }
    public string Description { get; set; } = "";
    public string Status { get; set; } = "Posted";
    public string SourceType { get; set; } = "Manual";
    public string SourceReference { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PostedAtUtc { get; set; }
    public ICollection<JournalLine> Lines { get; set; } = new List<JournalLine>();
}

public sealed class JournalLine
{
    public long Id { get; set; }
    public long JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }
    public int AccountId { get; set; }
    public ChartOfAccount? Account { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Memo { get; set; }
}


public sealed class FiscalPeriod
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
    public string? ClosedBy { get; set; }
}


public sealed class CustomerCrmNote
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Category { get; set; } = "General";
    public string Body { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AbandonedCart
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string ItemsJson { get; set; } = "[]";
    public int ItemCount { get; set; }
    public decimal EstimatedTotal { get; set; }
    public string Currency { get; set; } = "TOMAN";
    public string Status { get; set; } = "Open";
    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReminderQueuedAtUtc { get; set; }
    public DateTime? ConvertedAtUtc { get; set; }
}

public sealed class MarketingMessageOutbox
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Channel { get; set; } = "Email";
    public string Template { get; set; } = "AbandonedCart";
    public string Destination { get; set; } = "";
    public string PayloadJson { get; set; } = "{}";
    public string IdempotencyKey { get; set; } = "";
    public string Status { get; set; } = "PendingProvider";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
