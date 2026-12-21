using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Controllers;

[Authorize]
[ApiController]
[Route("api/wishlist")]
public class WishlistController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProductCardDto>>> Get()
    {
        var uid = User.GetUserId();
        var items = await db.WishlistItems.AsNoTracking()
            .Include(w => w.Product).ThenInclude(p => p.Brand)
            .Include(w => w.Product).ThenInclude(p => p.Category)
            .Where(w => w.UserId == uid)
            .OrderByDescending(w => w.Id)
            .ToListAsync();
        return items.Select(w => CatalogMap.Card(w.Product)).ToList();
    }

    [HttpGet("ids")]
    public async Task<ActionResult<List<int>>> Ids()
    {
        var uid = User.GetUserId();
        return await db.WishlistItems.Where(w => w.UserId == uid).Select(w => w.ProductId).ToListAsync();
    }

    [HttpPost("{productId:int}")]
    public async Task<IActionResult> Toggle(int productId)
    {
        var uid = User.GetUserId();
        var existing = await db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == uid && w.ProductId == productId);
        if (existing is not null)
        {
            db.WishlistItems.Remove(existing);
            await db.SaveChangesAsync();
            return Ok(new { added = false });
        }

        var exists = await db.Products.AnyAsync(p => p.Id == productId && p.IsActive);
        if (!exists) return NotFound(new { message = "Məhsul tapılmadı" });
        db.WishlistItems.Add(new WishlistItem { UserId = uid, ProductId = productId });
        await db.SaveChangesAsync();
        return Ok(new { added = true });
    }
}
