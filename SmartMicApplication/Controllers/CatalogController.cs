using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Controllers;

[ApiController]
[Route("api")]
public class CatalogController(AppDbContext db) : ControllerBase
{
    [HttpGet("home")]
    public async Task<ActionResult<HomeDto>> Home()
    {
        var announcements = await db.Announcements.AsNoTracking()
            .Where(a => a.IsActive)
            .Select(a => new AnnouncementDto(a.Id, a.Message, a.Tone, a.IsActive))
            .ToListAsync();
        var banners = await db.Banners.AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.SortOrder)
            .Select(b => new BannerDto(b.Id, b.Title, b.Subtitle, b.Cta, b.ImageUrl, b.LinkUrl, b.SortOrder, b.IsActive))
            .ToListAsync();
        var categories = await CategoryList(activeOnly: true);
        var brands = await db.Brands.AsNoTracking().OrderBy(b => b.Name).Select(b => new BrandDto(b.Id, b.Name, b.Slug)).ToListAsync();

        var products = db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Brand).Where(p => p.IsActive);
        var featured = await products.Where(p => p.IsFeatured).OrderByDescending(p => p.CreatedAt).Take(8).ToListAsync();
        var sale = await products.Where(p => p.CompareAtPrice != null && p.CompareAtPrice > p.Price).OrderByDescending(p => p.CreatedAt).Take(8).ToListAsync();
        var newest = await products.OrderByDescending(p => p.CreatedAt).Take(8).ToListAsync();

        return new HomeDto(
            announcements,
            banners,
            categories,
            brands,
            featured.Select(CatalogMap.Card).ToList(),
            sale.Select(CatalogMap.Card).ToList(),
            newest.Select(CatalogMap.Card).ToList());
    }

    [HttpGet("categories")]
    public async Task<ActionResult<List<CategoryDto>>> Categories() => await CategoryList(activeOnly: true);

    [HttpGet("brands")]
    public async Task<ActionResult<List<BrandDto>>> Brands() =>
        await db.Brands.AsNoTracking().OrderBy(b => b.Name).Select(b => new BrandDto(b.Id, b.Name, b.Slug)).ToListAsync();

    [HttpGet("banners")]
    public async Task<ActionResult<List<BannerDto>>> Banners() =>
        await db.Banners.AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.SortOrder)
            .Select(b => new BannerDto(b.Id, b.Title, b.Subtitle, b.Cta, b.ImageUrl, b.LinkUrl, b.SortOrder, b.IsActive))
            .ToListAsync();

    [HttpGet("announcements")]
    public async Task<ActionResult<List<AnnouncementDto>>> Announcements() =>
        await db.Announcements.AsNoTracking().Where(a => a.IsActive)
            .Select(a => new AnnouncementDto(a.Id, a.Message, a.Tone, a.IsActive))
            .ToListAsync();

    [HttpGet("products")]
    public async Task<ActionResult<PagedDto<ProductCardDto>>> Products(
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? brand,
        [FromQuery] decimal? min,
        [FromQuery] decimal? max,
        [FromQuery] bool? sale,
        [FromQuery] bool? featured,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 48);
        var query = db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Brand).Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            query = query.Where(p => p.Name.Contains(s) || p.Sku.Contains(s) || p.Brand.Name.Contains(s) || p.ShortDescription.Contains(s));
        }
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category.Slug == category);
        if (!string.IsNullOrWhiteSpace(brand)) query = query.Where(p => p.Brand.Slug == brand);
        if (min is not null) query = query.Where(p => p.Price >= min);
        if (max is not null) query = query.Where(p => p.Price <= max);
        if (sale == true) query = query.Where(p => p.CompareAtPrice != null && p.CompareAtPrice > p.Price);
        if (featured == true) query = query.Where(p => p.IsFeatured);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Rating).ThenByDescending(p => p.ReviewCount),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt)
        };

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedDto<ProductCardDto>(items.Select(CatalogMap.Card).ToList(), total, page, pageSize);
    }

    [HttpGet("products/{slug}")]
    public async Task<ActionResult<ProductDetailDto>> Product(string slug)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Reviews).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
        if (product is null) return NotFound(new { message = "Məhsul tapılmadı" });

        var related = await db.Products.AsNoTracking()
            .Include(p => p.Category).Include(p => p.Brand)
            .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
            .OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.Rating)
            .Take(4)
            .ToListAsync();
        return CatalogMap.Detail(product, related);
    }

    [Authorize]
    [HttpPost("products/{id:int}/reviews")]
    public async Task<IActionResult> Review(int id, ReviewWriteDto dto)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null) return NotFound(new { message = "Məhsul tapılmadı" });
        if (dto.Rating is < 1 or > 5) return BadRequest(new { message = "Reytinq 1 ilə 5 arasında olmalıdır" });
        var comment = (dto.Comment ?? "").Trim();
        if (comment.Length < 3) return BadRequest(new { message = "Rəy bir az daha uzun olsun" });

        var userId = User.GetUserId();
        var bought = await db.OrderItems.AnyAsync(i =>
            i.ProductId == id &&
            i.Order.UserId == userId &&
            i.Order.Status != OrderStatuses.Cancelled &&
            i.Order.PaymentStatus != PaymentStatuses.Unpaid);
        if (!bought) return BadRequest(new { message = "Rəy yalnız alınmış məhsul üçün yazıla bilər" });
        var existing = await db.Reviews.FirstOrDefaultAsync(r => r.ProductId == id && r.UserId == userId);
        if (existing is null)
            db.Reviews.Add(new Review { ProductId = id, UserId = userId, Rating = dto.Rating, Comment = comment });
        else
        {
            existing.Rating = dto.Rating;
            existing.Comment = comment;
            existing.CreatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();

        var stats = await db.Reviews.Where(r => r.ProductId == id)
            .GroupBy(_ => 1)
            .Select(g => new { Avg = g.Average(x => (double)x.Rating), Count = g.Count() })
            .FirstAsync();
        product.Rating = Math.Round(stats.Avg, 1);
        product.ReviewCount = stats.Count;
        await db.SaveChangesAsync();
        return Ok(new { message = "Rəyiniz qeyd olundu" });
    }

    private async Task<List<CategoryDto>> CategoryList(bool activeOnly)
    {
        var categories = await db.Categories.AsNoTracking()
            .Where(c => !activeOnly || c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        var counts = await db.Products.Where(p => p.IsActive)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();
        var map = counts.ToDictionary(x => x.Key, x => x.Count);
        return categories.Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Icon, c.SortOrder, c.IsActive, map.GetValueOrDefault(c.Id))).ToList();
    }
}
