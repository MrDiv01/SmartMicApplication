namespace SmartMicApplication.Models;

public class AppUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string? Phone { get; set; }
    public string Role { get; set; } = "Customer";
    public bool IsActive { get; set; } = true;
    public bool NotifyOrders { get; set; } = true;
    public bool NotifyDeals { get; set; }
    public bool NotifyStock { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Icon { get; set; } = "grid";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Brand
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Sku { get; set; } = "";
    public string ShortDescription { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public decimal ShippingFee { get; set; }
    public int Stock { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public double Rating { get; set; }
    public int ReviewCount { get; set; }
    public string SpecsJson { get; set; } = "[]";
    public string ImageUrl { get; set; } = "";
    public string Badge { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Review> Reviews { get; set; } = [];
}

public class Banner
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Cta { get; set; } = "Kəşf et";
    public string ImageUrl { get; set; } = "";
    public string LinkUrl { get; set; } = "/shop";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Announcement
{
    public int Id { get; set; }
    public string Message { get; set; } = "";
    public string Tone { get; set; } = "info";
    public bool IsActive { get; set; } = true;
}

public class Coupon
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "percent";
    public decimal Value { get; set; }
    public decimal MinOrder { get; set; }
    public int? UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }
}

public class CartItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
}

public class WishlistItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}

public class Order
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Status { get; set; } = OrderStatuses.Pending;
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total { get; set; }
    public string? CouponCode { get; set; }
    public string PaymentMethod { get; set; } = "cod";
    public string PaymentStatus { get; set; } = PaymentStatuses.Cod;
    public string? StripeSessionId { get; set; }
    public DateTime? PaidAt { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string ProductName { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public static class PaymentStatuses
{
    public const string Cod = "cod";
    public const string Unpaid = "unpaid";
    public const string Paid = "paid";
}

public static class OrderStatuses
{
    public const string AwaitingPayment = "AwaitingPayment";
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = [AwaitingPayment, Pending, Confirmed, Processing, Shipped, Delivered, Cancelled];
}

public static class ShopRules
{
    public static decimal ShippingFor(IEnumerable<(decimal Fee, int Quantity)> lines) =>
        lines.Sum(line => Math.Max(0, line.Fee) * Math.Max(0, line.Quantity));
}
