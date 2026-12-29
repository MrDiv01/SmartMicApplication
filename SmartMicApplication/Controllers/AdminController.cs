using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin")]
public class AdminController(AppDbContext db, OrderPayments payments) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var start = AzerbaijanTodayUtc();
        var orders = db.Orders.AsNoTracking();
        var revenue = await orders.Where(o => o.Status != OrderStatuses.Cancelled && o.PaymentStatus != PaymentStatuses.Unpaid).SumAsync(o => (decimal?)o.Total) ?? 0;
        var todayOrders = await orders.CountAsync(o => o.CreatedAt >= start);
        var pending = await orders.CountAsync(o => (o.Status == OrderStatuses.Pending || o.Status == OrderStatuses.Confirmed) && o.PaymentStatus != PaymentStatuses.Unpaid);
        var productCount = await db.Products.CountAsync(p => p.IsActive);
        var customers = await db.Users.CountAsync(u => u.Role == "Customer");
        var low = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Stock <= 5)
            .OrderBy(p => p.Stock)
            .Take(6)
            .Select(p => new { p.Id, p.Name, p.Stock, p.ImageUrl })
            .ToListAsync();
        var recent = await db.Orders.AsNoTracking().Include(o => o.User).Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt).Take(6).ToListAsync();

        return Ok(new
        {
            revenue,
            todayOrders,
            pending,
            productCount,
            customers,
            lowStock = low,
            recent = recent.Select(CatalogMap.Order)
        });
    }

    [HttpGet("products")]
    public async Task<ActionResult<List<ProductAdminDto>>> Products([FromQuery] string? q)
    {
        var query = db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Brand).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            query = query.Where(p => p.Name.Contains(s) || p.Sku.Contains(s));
        }
        var items = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return items.Select(CatalogMap.Admin).ToList();
    }

    [HttpPost("products")]
    public async Task<ActionResult<ProductAdminDto>> CreateProduct(ProductWriteDto dto)
    {
        var error = await ValidateProduct(dto);
        if (error is not null) return BadRequest(new { message = error });
        var sku = string.IsNullOrWhiteSpace(dto.Sku) ? await UniqueSku() : dto.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Sku == sku)) return BadRequest(new { message = "Bu SKU artıq var" });

        var product = new Product { Sku = sku, CreatedAt = DateTime.UtcNow };
        ApplyProduct(product, dto);
        product.Slug = await UniqueSlug(CatalogMap.Slugify(dto.Name));
        db.Products.Add(product);
        await db.SaveChangesAsync();
        await db.Entry(product).Reference(p => p.Category).LoadAsync();
        await db.Entry(product).Reference(p => p.Brand).LoadAsync();
        return CatalogMap.Admin(product);
    }

    [HttpPut("products/{id:int}")]
    public async Task<ActionResult<ProductAdminDto>> UpdateProduct(int id, ProductWriteDto dto)
    {
        var product = await db.Products.Include(p => p.Category).Include(p => p.Brand).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound(new { message = "Məhsul tapılmadı" });
        var error = await ValidateProduct(dto);
        if (error is not null) return BadRequest(new { message = error });
        var sku = string.IsNullOrWhiteSpace(dto.Sku) ? product.Sku : dto.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Sku == sku && p.Id != id)) return BadRequest(new { message = "Bu SKU artıq var" });
        product.Sku = sku;
        var slug = CatalogMap.Slugify(dto.Name);
        if (slug != product.Slug) product.Slug = await UniqueSlug(slug);
        ApplyProduct(product, dto);
        await db.SaveChangesAsync();
        await db.Entry(product).Reference(p => p.Category).LoadAsync();
        await db.Entry(product).Reference(p => p.Brand).LoadAsync();
        return CatalogMap.Admin(product);
    }

    [HttpDelete("products/{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound(new { message = "Məhsul tapılmadı" });
        if (await db.OrderItems.AnyAsync(i => i.ProductId == id))
        {
            product.IsActive = false;
            await db.SaveChangesAsync();
            return Ok(new { message = "Məhsul sifarişlərdə olduğu üçün satışdan çıxarıldı", deactivated = true });
        }
        db.CartItems.RemoveRange(db.CartItems.Where(c => c.ProductId == id));
        db.WishlistItems.RemoveRange(db.WishlistItems.Where(w => w.ProductId == id));
        db.Reviews.RemoveRange(db.Reviews.Where(r => r.ProductId == id));
        db.Products.Remove(product);
        await db.SaveChangesAsync();
        return Ok(new { message = "Məhsul silindi", deactivated = false });
    }

    [HttpGet("categories")]
    public async Task<ActionResult<List<CategoryDto>>> Categories()
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        var counts = await db.Products.GroupBy(p => p.CategoryId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var map = counts.ToDictionary(x => x.Key, x => x.Count);
        return categories.Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Icon, c.SortOrder, c.IsActive, map.GetValueOrDefault(c.Id))).ToList();
    }

    [HttpPost("categories")]
    public async Task<ActionResult<CategoryDto>> CreateCategory(CategoryWriteDto dto)
    {
        var name = (dto.Name ?? "").Trim();
        if (name.Length < 2) return BadRequest(new { message = "Kateqoriya adını yazın" });
        var category = new Category
        {
            Name = name,
            Slug = await UniqueCategorySlug(CatalogMap.Slugify(name)),
            Icon = string.IsNullOrWhiteSpace(dto.Icon) ? "grid" : dto.Icon.Trim(),
            SortOrder = dto.SortOrder,
            IsActive = dto.IsActive
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return new CategoryDto(category.Id, category.Name, category.Slug, category.Icon, category.SortOrder, category.IsActive, 0);
    }

    [HttpPut("categories/{id:int}")]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(int id, CategoryWriteDto dto)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound(new { message = "Kateqoriya tapılmadı" });
        var name = (dto.Name ?? "").Trim();
        if (name.Length < 2) return BadRequest(new { message = "Kateqoriya adını yazın" });
        category.Name = name;
        category.Icon = string.IsNullOrWhiteSpace(dto.Icon) ? "grid" : dto.Icon.Trim();
        category.SortOrder = dto.SortOrder;
        category.IsActive = dto.IsActive;
        await db.SaveChangesAsync();
        var count = await db.Products.CountAsync(p => p.CategoryId == id);
        return new CategoryDto(category.Id, category.Name, category.Slug, category.Icon, category.SortOrder, category.IsActive, count);
    }

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        if (await db.Products.AnyAsync(p => p.CategoryId == id))
            return BadRequest(new { message = "Bu kateqoriyada məhsul var" });
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound(new { message = "Kateqoriya tapılmadı" });
        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        return Ok(new { message = "Kateqoriya silindi" });
    }

    [HttpGet("brands")]
    public async Task<ActionResult<List<BrandDto>>> Brands() =>
        await db.Brands.AsNoTracking().OrderBy(b => b.Name).Select(b => new BrandDto(b.Id, b.Name, b.Slug)).ToListAsync();

    [HttpPost("brands")]
    public async Task<ActionResult<BrandDto>> CreateBrand(BrandWriteDto dto)
    {
        var name = (dto.Name ?? "").Trim();
        if (name.Length < 2) return BadRequest(new { message = "Brend adını yazın" });
        var slug = await UniqueBrandSlug(CatalogMap.Slugify(name));
        var brand = new Brand { Name = name, Slug = slug };
        db.Brands.Add(brand);
        await db.SaveChangesAsync();
        return new BrandDto(brand.Id, brand.Name, brand.Slug);
    }

    [HttpGet("orders")]
    public async Task<ActionResult<List<OrderDto>>> Orders([FromQuery] string? status)
    {
        await payments.ReconcileOpenAsync();
        var query = db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(o => o.Status == status);
        var list = await query.OrderByDescending(o => o.CreatedAt).Take(200).ToListAsync();
        return list.Select(CatalogMap.Order).ToList();
    }

    [HttpGet("orders/{id:int}")]
    public async Task<ActionResult<OrderDto>> Order(int id)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.User).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound(new { message = "Sifariş tapılmadı" });
        return CatalogMap.Order(order);
    }

    [HttpPatch("orders/{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, StatusDto dto)
    {
        if (dto.Status is null || !OrderStatuses.All.Contains(dto.Status))
            return BadRequest(new { message = "Status yanlışdır" });
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound(new { message = "Sifariş tapılmadı" });
        await payments.ReconcileAsync(order);
        if (order.Status == dto.Status) return Ok(new { message = "Status eyni qaldı", status = order.Status });
        if (dto.Status == OrderStatuses.AwaitingPayment)
            return BadRequest(new { message = "Ödəniş gözləyən status əl ilə verilə bilməz" });
        if (order.PaymentMethod == "card" && order.PaymentStatus != PaymentStatuses.Paid && dto.Status != OrderStatuses.Cancelled)
            return BadRequest(new { message = "Kart ödənişi tamamlanmadan sifariş icra oluna bilməz" });

        if (dto.Status == OrderStatuses.Cancelled && order.Status != OrderStatuses.Cancelled)
        {
            if (order.PaymentMethod == "card" && order.PaymentStatus != PaymentStatuses.Paid)
            {
                await payments.CancelUnpaidAsync(order, expireSession: true);
                return Ok(new { message = "Status yeniləndi", status = OrderStatuses.Cancelled });
            }
            foreach (var item in order.Items)
            {
                var product = await db.Products.FirstAsync(p => p.Id == item.ProductId);
                product.Stock += item.Quantity;
            }
        }
        else if (order.Status == OrderStatuses.Cancelled && dto.Status != OrderStatuses.Cancelled)
        {
            foreach (var item in order.Items)
            {
                var product = await db.Products.FirstAsync(p => p.Id == item.ProductId);
                if (product.Stock < item.Quantity)
                    return BadRequest(new { message = $"{product.Name} üçün stok çatmır" });
                product.Stock -= item.Quantity;
            }
        }

        order.Status = dto.Status;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { message = "Status yeniləndi", status = order.Status });
    }

    [HttpGet("banners")]
    public async Task<ActionResult<List<BannerDto>>> Banners() =>
        await db.Banners.AsNoTracking().OrderBy(b => b.SortOrder)
            .Select(b => new BannerDto(b.Id, b.Title, b.Subtitle, b.Cta, b.ImageUrl, b.LinkUrl, b.SortOrder, b.IsActive))
            .ToListAsync();

    [HttpPost("banners")]
    public async Task<ActionResult<BannerDto>> CreateBanner(BannerWriteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) return BadRequest(new { message = "Banner başlığını yazın" });
        var banner = new Banner();
        ApplyBanner(banner, dto);
        db.Banners.Add(banner);
        await db.SaveChangesAsync();
        return BannerOf(banner);
    }

    [HttpPut("banners/{id:int}")]
    public async Task<ActionResult<BannerDto>> UpdateBanner(int id, BannerWriteDto dto)
    {
        var banner = await db.Banners.FirstOrDefaultAsync(b => b.Id == id);
        if (banner is null) return NotFound(new { message = "Banner tapılmadı" });
        if (string.IsNullOrWhiteSpace(dto.Title)) return BadRequest(new { message = "Banner başlığını yazın" });
        ApplyBanner(banner, dto);
        await db.SaveChangesAsync();
        return BannerOf(banner);
    }

    [HttpDelete("banners/{id:int}")]
    public async Task<IActionResult> DeleteBanner(int id)
    {
        var banner = await db.Banners.FirstOrDefaultAsync(b => b.Id == id);
        if (banner is null) return NotFound(new { message = "Banner tapılmadı" });
        db.Banners.Remove(banner);
        await db.SaveChangesAsync();
        return Ok(new { message = "Banner silindi" });
    }

    [HttpGet("announcements")]
    public async Task<ActionResult<List<AnnouncementDto>>> Announcements() =>
        await db.Announcements.AsNoTracking().OrderByDescending(a => a.Id)
            .Select(a => new AnnouncementDto(a.Id, a.Message, a.Tone, a.IsActive)).ToListAsync();

    [HttpPost("announcements")]
    public async Task<ActionResult<AnnouncementDto>> CreateAnnouncement(AnnouncementWriteDto dto)
    {
        var message = (dto.Message ?? "").Trim();
        if (message.Length < 3) return BadRequest(new { message = "Elan mətnini yazın" });
        var item = new Announcement { Message = message, Tone = Tone(dto.Tone), IsActive = dto.IsActive };
        db.Announcements.Add(item);
        await db.SaveChangesAsync();
        return new AnnouncementDto(item.Id, item.Message, item.Tone, item.IsActive);
    }

    [HttpPut("announcements/{id:int}")]
    public async Task<ActionResult<AnnouncementDto>> UpdateAnnouncement(int id, AnnouncementWriteDto dto)
    {
        var item = await db.Announcements.FirstOrDefaultAsync(a => a.Id == id);
        if (item is null) return NotFound(new { message = "Elan tapılmadı" });
        var message = (dto.Message ?? "").Trim();
        if (message.Length < 3) return BadRequest(new { message = "Elan mətnini yazın" });
        item.Message = message;
        item.Tone = Tone(dto.Tone);
        item.IsActive = dto.IsActive;
        await db.SaveChangesAsync();
        return new AnnouncementDto(item.Id, item.Message, item.Tone, item.IsActive);
    }

    [HttpDelete("announcements/{id:int}")]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        var item = await db.Announcements.FirstOrDefaultAsync(a => a.Id == id);
        if (item is null) return NotFound(new { message = "Elan tapılmadı" });
        db.Announcements.Remove(item);
        await db.SaveChangesAsync();
        return Ok(new { message = "Elan silindi" });
    }

    [HttpGet("coupons")]
    public async Task<ActionResult<List<CouponDto>>> Coupons() =>
        await db.Coupons.AsNoTracking().OrderByDescending(c => c.Id).Select(c => new CouponDto(
            c.Id, c.Code, c.Description, c.Type, c.Value, c.MinOrder, c.UsageLimit, c.UsedCount, c.IsActive, c.ExpiresAt)).ToListAsync();

    [HttpPost("coupons")]
    public async Task<ActionResult<CouponDto>> CreateCoupon(CouponWriteDto dto)
    {
        var error = ValidateCoupon(dto, out var code);
        if (error is not null) return BadRequest(new { message = error });
        if (await db.Coupons.AnyAsync(c => c.Code == code)) return BadRequest(new { message = "Bu kod artıq var" });
        var coupon = new Coupon { Code = code };
        ApplyCoupon(coupon, dto);
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        return CouponOf(coupon);
    }

    [HttpPut("coupons/{id:int}")]
    public async Task<ActionResult<CouponDto>> UpdateCoupon(int id, CouponWriteDto dto)
    {
        var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Id == id);
        if (coupon is null) return NotFound(new { message = "Kupon tapılmadı" });
        var error = ValidateCoupon(dto, out var code);
        if (error is not null) return BadRequest(new { message = error });
        if (await db.Coupons.AnyAsync(c => c.Code == code && c.Id != id)) return BadRequest(new { message = "Bu kod artıq var" });
        coupon.Code = code;
        ApplyCoupon(coupon, dto);
        await db.SaveChangesAsync();
        return CouponOf(coupon);
    }

    [HttpDelete("coupons/{id:int}")]
    public async Task<IActionResult> DeleteCoupon(int id)
    {
        var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Id == id);
        if (coupon is null) return NotFound(new { message = "Kupon tapılmadı" });
        db.Coupons.Remove(coupon);
        await db.SaveChangesAsync();
        return Ok(new { message = "Kupon silindi" });
    }

    [HttpGet("users")]
    public async Task<ActionResult<List<UserAdminDto>>> Users() =>
        await db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt)
            .Select(u => new UserAdminDto(u.Id, u.FullName, u.Email, u.Phone, u.Role, u.IsActive, u.CreatedAt))
            .ToListAsync();

    [HttpPatch("users/{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, ActiveDto dto)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound(new { message = "İstifadəçi tapılmadı" });
        if (user.Id == User.GetUserId() && !dto.IsActive)
            return BadRequest(new { message = "Öz hesabınızı bağlaya bilməzsiniz" });
        if (user.Role == "Admin" && !dto.IsActive)
        {
            var others = await db.Users.CountAsync(u => u.Role == "Admin" && u.IsActive && u.Id != id);
            if (others == 0) return BadRequest(new { message = "Son aktiv admini bağlamaq olmaz" });
        }
        user.IsActive = dto.IsActive;
        await db.SaveChangesAsync();
        return Ok(new { message = dto.IsActive ? "Hesab aktiv edildi" : "Hesab donduruldu", isActive = user.IsActive });
    }

    private async Task<string?> ValidateProduct(ProductWriteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length < 2) return "Məhsul adını yazın";
        if (dto.Price <= 0) return "Qiymət 0-dan böyük olmalıdır";
        if (dto.ShippingFee < 0) return "Çatdırılma məbləği mənfi ola bilməz";
        if (dto.Stock < 0) return "Stok mənfi ola bilməz";
        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId)) return "Kateqoriya seçin";
        if (!await db.Brands.AnyAsync(b => b.Id == dto.BrandId)) return "Brend seçin";
        return null;
    }

    private static void ApplyProduct(Product product, ProductWriteDto dto)
    {
        product.Name = dto.Name.Trim();
        product.ShortDescription = (dto.ShortDescription ?? "").Trim();
        product.Description = (dto.Description ?? "").Trim();
        product.Price = dto.Price;
        product.CompareAtPrice = dto.CompareAtPrice is > 0 && dto.CompareAtPrice > dto.Price ? dto.CompareAtPrice : null;
        product.ShippingFee = dto.ShippingFee;
        product.Stock = dto.Stock;
        product.CategoryId = dto.CategoryId;
        product.BrandId = dto.BrandId;
        product.IsFeatured = dto.IsFeatured;
        product.IsActive = dto.IsActive;
        product.ImageUrl = (dto.ImageUrl ?? "").Trim();
        product.Badge = (dto.Badge ?? "").Trim();
        product.SpecsJson = CatalogMap.WriteSpecs(dto.Specs?.Where(s => !string.IsNullOrWhiteSpace(s.K) && !string.IsNullOrWhiteSpace(s.V)));
    }

    private static void ApplyBanner(Banner banner, BannerWriteDto dto)
    {
        banner.Title = dto.Title.Trim();
        banner.Subtitle = (dto.Subtitle ?? "").Trim();
        banner.Cta = string.IsNullOrWhiteSpace(dto.Cta) ? "Kəşf et" : dto.Cta.Trim();
        banner.ImageUrl = (dto.ImageUrl ?? "").Trim();
        banner.LinkUrl = SafeStorePath(dto.LinkUrl);
        banner.SortOrder = dto.SortOrder;
        banner.IsActive = dto.IsActive;
    }

    private static BannerDto BannerOf(Banner b) =>
        new(b.Id, b.Title, b.Subtitle, b.Cta, b.ImageUrl, b.LinkUrl, b.SortOrder, b.IsActive);

    private static string? ValidateCoupon(CouponWriteDto dto, out string code)
    {
        code = (dto.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length < 3) return "Kupon kodu ən az 3 simvol olmalıdır";
        if (dto.Type is not ("percent" or "fixed")) return "Kupon tipi percent və ya fixed olmalıdır";
        if (dto.Value <= 0) return "Endirim dəyəri 0-dan böyük olmalıdır";
        if (dto.Type == "percent" && dto.Value > 90) return "Faiz 90-dan çox ola bilməz";
        if (dto.MinOrder < 0) return "Minimum məbləğ mənfi ola bilməz";
        return null;
    }

    private static void ApplyCoupon(Coupon coupon, CouponWriteDto dto)
    {
        coupon.Description = (dto.Description ?? "").Trim();
        coupon.Type = dto.Type;
        coupon.Value = dto.Value;
        coupon.MinOrder = dto.MinOrder;
        coupon.UsageLimit = dto.UsageLimit is > 0 ? dto.UsageLimit : null;
        coupon.IsActive = dto.IsActive;
        coupon.ExpiresAt = dto.ExpiresAt;
    }

    private static CouponDto CouponOf(Coupon c) =>
        new(c.Id, c.Code, c.Description, c.Type, c.Value, c.MinOrder, c.UsageLimit, c.UsedCount, c.IsActive, c.ExpiresAt);

    private static string Tone(string? tone) => tone is "promo" or "warn" or "info" ? tone : "info";

    private static string SafeStorePath(string? value)
    {
        var path = (value ?? "").Trim();
        if (path.Length == 0 || !path.StartsWith('/') || path.StartsWith("//") || path.Contains('\\') || path.Contains(':'))
            return "/shop";
        return path;
    }

    private async Task<string> UniqueSlug(string baseSlug)
    {
        var slug = string.IsNullOrWhiteSpace(baseSlug) ? "mehsul" : baseSlug;
        var candidate = slug;
        var i = 2;
        while (await db.Products.AnyAsync(p => p.Slug == candidate))
            candidate = $"{slug}-{i++}";
        return candidate;
    }

    private async Task<string> UniqueCategorySlug(string baseSlug)
    {
        var slug = string.IsNullOrWhiteSpace(baseSlug) ? "kateqoriya" : baseSlug;
        var candidate = slug;
        var i = 2;
        while (await db.Categories.AnyAsync(c => c.Slug == candidate))
            candidate = $"{slug}-{i++}";
        return candidate;
    }

    private async Task<string> UniqueBrandSlug(string baseSlug)
    {
        var slug = string.IsNullOrWhiteSpace(baseSlug) ? "brend" : baseSlug;
        var candidate = slug;
        var i = 2;
        while (await db.Brands.AnyAsync(b => b.Slug == candidate))
            candidate = $"{slug}-{i++}";
        return candidate;
    }

    private async Task<string> UniqueSku()
    {
        for (var i = 0; i < 8; i++)
        {
            var sku = $"SM-{Random.Shared.Next(100000, 999999)}";
            if (!await db.Products.AnyAsync(p => p.Sku == sku)) return sku;
        }
        return $"SM-{DateTime.UtcNow:yyMMddHHmmss}";
    }

    private static DateTime AzerbaijanTodayUtc()
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Azerbaijan Standard Time");
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            return TimeZoneInfo.ConvertTimeToUtc(local.Date, tz);
        }
        catch
        {
            return DateTime.UtcNow.Date;
        }
    }
}
