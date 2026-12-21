using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Controllers;

[Authorize]
[ApiController]
[Route("api/cart")]
public class CartController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartDto>> Get() => await Build();

    [HttpPost]
    public async Task<ActionResult<CartDto>> Add(CartAddDto dto)
    {
        if (dto.Quantity < 1) return BadRequest(new { message = "Say yanlışdır" });
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.IsActive);
        if (product is null) return NotFound(new { message = "Məhsul tapılmadı" });

        var uid = User.GetUserId();
        var line = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == uid && c.ProductId == dto.ProductId);
        var next = (line?.Quantity ?? 0) + dto.Quantity;
        if (next > product.Stock) return BadRequest(new { message = "Stok kifayət etmir" });
        if (line is null) db.CartItems.Add(new CartItem { UserId = uid, ProductId = dto.ProductId, Quantity = dto.Quantity });
        else line.Quantity = next;
        await db.SaveChangesAsync();
        return await Build();
    }

    [HttpPut("{productId:int}")]
    public async Task<ActionResult<CartDto>> SetQty(int productId, QtyDto dto)
    {
        var uid = User.GetUserId();
        var line = await db.CartItems.Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.UserId == uid && c.ProductId == productId);
        if (line is null) return NotFound(new { message = "Məhsul səbətdə yoxdur" });
        if (dto.Quantity <= 0) db.CartItems.Remove(line);
        else
        {
            if (dto.Quantity > line.Product.Stock) return BadRequest(new { message = "Stok kifayət etmir" });
            line.Quantity = dto.Quantity;
        }
        await db.SaveChangesAsync();
        return await Build();
    }

    [HttpDelete("{productId:int}")]
    public async Task<ActionResult<CartDto>> Remove(int productId)
    {
        var uid = User.GetUserId();
        var line = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == uid && c.ProductId == productId);
        if (line is not null) db.CartItems.Remove(line);
        await db.SaveChangesAsync();
        return await Build();
    }

    [HttpDelete]
    public async Task<ActionResult<CartDto>> Clear()
    {
        var uid = User.GetUserId();
        db.CartItems.RemoveRange(db.CartItems.Where(c => c.UserId == uid));
        await db.SaveChangesAsync();
        return await Build();
    }

    [HttpPost("merge")]
    public async Task<ActionResult<CartDto>> Merge(MergeCartDto dto)
    {
        var uid = User.GetUserId();
        foreach (var item in dto.Items ?? [])
        {
            if (item.Quantity < 1) continue;
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId && p.IsActive);
            if (product is null || product.Stock < 1) continue;
            var line = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == uid && c.ProductId == item.ProductId);
            var next = Math.Min(product.Stock, (line?.Quantity ?? 0) + item.Quantity);
            if (line is null) db.CartItems.Add(new CartItem { UserId = uid, ProductId = item.ProductId, Quantity = next });
            else line.Quantity = next;
        }
        await db.SaveChangesAsync();
        return await Build();
    }

    private async Task<CartDto> Build()
    {
        var uid = User.GetUserId();
        var lines = await db.CartItems.AsNoTracking()
            .Include(c => c.Product).ThenInclude(p => p.Brand)
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .Where(c => c.UserId == uid)
            .ToListAsync();
        var mapped = lines.Select(l => new CartLineDto(l.Id, l.ProductId, l.Quantity, CatalogMap.Card(l.Product))).ToList();
        return new CartDto(mapped, mapped.Sum(l => l.Product.Price * l.Quantity));
    }
}
