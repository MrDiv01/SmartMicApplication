using System.Security.Claims;
using System.Text;
using System.Text.Json;
using SmartMicApplication.Models;

namespace SmartMicApplication.Services;

public static class CatalogMap
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public static List<SpecDto> ReadSpecs(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<SpecDto>>(json, JsonOpts) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static string WriteSpecs(IEnumerable<SpecDto>? specs) =>
        JsonSerializer.Serialize(specs ?? [], JsonOpts);

    public static ProductCardDto Card(Product p) => new(
        p.Id,
        p.Name,
        p.Slug,
        p.Sku,
        p.ShortDescription,
        p.Price,
        p.CompareAtPrice,
        p.ShippingFee,
        p.Stock,
        p.CategoryId,
        p.Category?.Name ?? "",
        p.Category?.Slug ?? "",
        p.BrandId,
        p.Brand?.Name ?? "",
        p.Brand?.Slug ?? "",
        p.IsFeatured,
        p.IsActive,
        p.Rating,
        p.ReviewCount,
        p.ImageUrl,
        p.Badge);

    public static ProductDetailDto Detail(Product p, IEnumerable<Product> related) => new(
        p.Id,
        p.Name,
        p.Slug,
        p.Sku,
        p.ShortDescription,
        p.Description,
        p.Price,
        p.CompareAtPrice,
        p.ShippingFee,
        p.Stock,
        p.Category?.Name ?? "",
        p.Category?.Slug ?? "",
        p.Brand?.Name ?? "",
        p.IsFeatured,
        p.Rating,
        p.ReviewCount,
        p.ImageUrl,
        p.Badge,
        ReadSpecs(p.SpecsJson),
        p.Reviews
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto(r.Id, r.User?.FullName ?? "İstifadəçi", r.Rating, r.Comment, r.CreatedAt))
            .ToList(),
        related.Select(Card).ToList());

    public static ProductAdminDto Admin(Product p) => new(
        p.Id,
        p.Name,
        p.Slug,
        p.Sku,
        p.ShortDescription,
        p.Description,
        p.Price,
        p.CompareAtPrice,
        p.ShippingFee,
        p.Stock,
        p.CategoryId,
        p.Category?.Name ?? "",
        p.BrandId,
        p.Brand?.Name ?? "",
        p.IsFeatured,
        p.IsActive,
        p.Rating,
        p.ImageUrl,
        p.Badge,
        ReadSpecs(p.SpecsJson));

    public static OrderDto Order(Order o) => new(
        o.Id,
        o.Number,
        o.Status,
        o.Subtotal,
        o.Discount,
        o.Shipping,
        o.Total,
        o.CouponCode,
        o.PaymentMethod,
        string.IsNullOrWhiteSpace(o.PaymentStatus) ? PaymentStatuses.Cod : o.PaymentStatus,
        o.FullName,
        o.Phone,
        o.City,
        o.Address,
        o.Note,
        o.CreatedAt,
        o.PaidAt,
        o.User?.FullName ?? o.FullName,
        o.User?.Email ?? "",
        o.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.ImageUrl, i.UnitPrice, i.Quantity, i.Product?.Slug)).ToList());

    public static UserDto User(AppUser u) => new(u.Id, u.FullName, u.Email, u.Phone, u.Role, u.NotifyOrders, u.NotifyDeals, u.NotifyStock);

    public static string Slugify(string text)
    {
        var map = new Dictionary<char, string>
        {
            ['ə'] = "e", ['ı'] = "i", ['ö'] = "o", ['ü'] = "u", ['ş'] = "s", ['ç'] = "c", ['ğ'] = "g"
        };
        var sb = new StringBuilder();
        foreach (var ch in text.Trim().ToLowerInvariant())
        {
            if (map.TryGetValue(ch, out var rep)) sb.Append(rep);
            else if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length == 0 || sb[^1] != '-') sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }

    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
