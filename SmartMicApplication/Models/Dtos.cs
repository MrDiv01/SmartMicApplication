namespace SmartMicApplication.Models;

public record SpecDto(string K, string V);

public record UserDto(int Id, string FullName, string Email, string? Phone, string Role, bool NotifyOrders, bool NotifyDeals, bool NotifyStock);

public record AuthResponse(string Token, UserDto User);

public record RegisterDto(string FullName, string Email, string Password, string? Phone);

public record LoginDto(string Email, string Password);

public record ProfileDto(string FullName, string? Phone);

public record SettingsDto(bool NotifyOrders, bool NotifyDeals, bool NotifyStock);

public record PasswordDto(string Current, string Next);

public record ProductCardDto(
    int Id,
    string Name,
    string Slug,
    string Sku,
    string ShortDescription,
    decimal Price,
    decimal? CompareAtPrice,
    decimal ShippingFee,
    int Stock,
    int CategoryId,
    string Category,
    string CategorySlug,
    int BrandId,
    string Brand,
    string BrandSlug,
    bool IsFeatured,
    bool IsActive,
    double Rating,
    int ReviewCount,
    string ImageUrl,
    string Badge);

public record ReviewDto(int Id, string UserName, int Rating, string Comment, DateTime CreatedAt);

public record ProductDetailDto(
    int Id,
    string Name,
    string Slug,
    string Sku,
    string ShortDescription,
    string Description,
    decimal Price,
    decimal? CompareAtPrice,
    decimal ShippingFee,
    int Stock,
    string Category,
    string CategorySlug,
    string Brand,
    bool IsFeatured,
    double Rating,
    int ReviewCount,
    string ImageUrl,
    string Badge,
    List<SpecDto> Specs,
    List<ReviewDto> Reviews,
    List<ProductCardDto> Related);

public record ProductAdminDto(
    int Id,
    string Name,
    string Slug,
    string Sku,
    string ShortDescription,
    string Description,
    decimal Price,
    decimal? CompareAtPrice,
    decimal ShippingFee,
    int Stock,
    int CategoryId,
    string Category,
    int BrandId,
    string Brand,
    bool IsFeatured,
    bool IsActive,
    double Rating,
    string ImageUrl,
    string Badge,
    List<SpecDto> Specs);

public record ProductWriteDto(
    string Name,
    string? Sku,
    string? ShortDescription,
    string? Description,
    decimal Price,
    decimal? CompareAtPrice,
    decimal ShippingFee,
    int Stock,
    int CategoryId,
    int BrandId,
    bool IsFeatured,
    bool IsActive,
    string? ImageUrl,
    string? Badge,
    List<SpecDto>? Specs);

public record CategoryDto(int Id, string Name, string Slug, string Icon, int SortOrder, bool IsActive, int ProductCount);

public record CategoryWriteDto(string Name, string? Icon, int SortOrder, bool IsActive);

public record BrandDto(int Id, string Name, string Slug);

public record BrandWriteDto(string Name);

public record BannerDto(int Id, string Title, string Subtitle, string Cta, string ImageUrl, string LinkUrl, int SortOrder, bool IsActive);

public record BannerWriteDto(string Title, string? Subtitle, string? Cta, string? ImageUrl, string? LinkUrl, int SortOrder, bool IsActive);

public record AnnouncementDto(int Id, string Message, string Tone, bool IsActive);

public record AnnouncementWriteDto(string Message, string? Tone, bool IsActive);

public record CouponDto(
    int Id,
    string Code,
    string Description,
    string Type,
    decimal Value,
    decimal MinOrder,
    int? UsageLimit,
    int UsedCount,
    bool IsActive,
    DateTime? ExpiresAt);

public record CouponWriteDto(
    string Code,
    string? Description,
    string Type,
    decimal Value,
    decimal MinOrder,
    int? UsageLimit,
    bool IsActive,
    DateTime? ExpiresAt);

public record CouponCheckDto(string Code, decimal Subtotal);

public record CouponCheckResult(string Code, string Description, decimal Discount);

public record PagedDto<T>(List<T> Items, int Total, int Page, int PageSize);

public record HomeDto(
    List<AnnouncementDto> Announcements,
    List<BannerDto> Banners,
    List<CategoryDto> Categories,
    List<BrandDto> Brands,
    List<ProductCardDto> Featured,
    List<ProductCardDto> OnSale,
    List<ProductCardDto> Newest);

public record CartLineDto(int Id, int ProductId, int Quantity, ProductCardDto Product);

public record CartDto(List<CartLineDto> Items, decimal Subtotal);

public record CartAddDto(int ProductId, int Quantity);

public record QtyDto(int Quantity);

public record MergeItemDto(int ProductId, int Quantity);

public record MergeCartDto(List<MergeItemDto>? Items);

public record ReviewWriteDto(int Rating, string? Comment);

public record OrderItemDto(int ProductId, string ProductName, string ImageUrl, decimal UnitPrice, int Quantity, string? Slug);

public record OrderDto(
    int Id,
    string Number,
    string Status,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Total,
    string? CouponCode,
    string PaymentMethod,
    string PaymentStatus,
    string FullName,
    string Phone,
    string City,
    string Address,
    string? Note,
    DateTime CreatedAt,
    DateTime? PaidAt,
    string CustomerName,
    string CustomerEmail,
    List<OrderItemDto> Items);

public record GeoPlaceDto(string Label, string Address, string? City, double Lat, double Lon);

public record CheckoutDto(
    string FullName,
    string Phone,
    string City,
    string Address,
    string? Note,
    string PaymentMethod,
    string? CouponCode);

public record CheckoutResultDto(OrderDto Order, string? CheckoutUrl);

public record ConfirmPaymentDto(string SessionId);

public record PayLinkDto(string CheckoutUrl);

public record PaymentConfigDto(bool CardEnabled, string? PublishableKey);

public record StatusDto(string Status);

public record ActiveDto(bool IsActive);

public record UserAdminDto(int Id, string FullName, string Email, string? Phone, string Role, bool IsActive, DateTime CreatedAt);
