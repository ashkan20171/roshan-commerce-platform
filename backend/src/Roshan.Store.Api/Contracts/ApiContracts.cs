using System.ComponentModel.DataAnnotations;

namespace Roshan.Store.Api.Contracts;

public sealed record RegisterRequest(
    [Required, StringLength(120, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, MinLength(8), StringLength(100)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(100)] string Password);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
public sealed record UserDto(int Id, string FullName, string Email, string Role);

public sealed record ProductDto(
    int Id, string Name, string Slug, string Description, decimal Price,
    decimal? CompareAtPrice, string Tone, string? ImageUrl, int StockQuantity,
    bool IsFeatured, string Category, string CategorySlug);

public sealed record ProductUpsertRequest(
    [Required, StringLength(180, MinimumLength = 2)] string Name,
    [Required, StringLength(200)] string Slug,
    [StringLength(3000)] string Description,
    [Range(typeof(decimal), "0.01", "999999999")] decimal Price,
    [Range(typeof(decimal), "0", "999999999")] decimal? CompareAtPrice,
    [StringLength(80)] string Tone,
    [StringLength(500)] string? ImageUrl,
    [Range(0, 1000000)] int StockQuantity,
    bool IsActive,
    bool IsFeatured,
    [Range(1, int.MaxValue)] int CategoryId);

public sealed record CreateOrderRequest(
    [Required, StringLength(120, MinimumLength = 2)] string RecipientName,
    [Required, Phone, StringLength(30)] string PhoneNumber,
    [Required, StringLength(500, MinimumLength = 10)] string ShippingAddress,
    [Required, MinLength(1)] List<CreateOrderItemRequest> Items,
    [StringLength(40)] string? CouponCode = null);

public sealed record CreateOrderItemRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 20)] int Quantity);

public sealed record OrderDto(
    int Id, string OrderNumber, DateTime CreatedAtUtc, string Status,
    decimal Subtotal, decimal ShippingCost, decimal Total,
    string RecipientName, string ShippingAddress,
    IReadOnlyList<OrderItemDto> Items, string? ShippingProvider = null, string? TrackingNumber = null,
    DateTime? ShippedAtUtc = null, DateTime? DeliveredAtUtc = null);

public sealed record OrderItemDto(int ProductId, string ProductName, decimal UnitPrice, int Quantity);
