using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Controllers;

[ApiController]
public class OrdersController(AppDbContext db, StripePay stripe, OrderPayments payments, IHostEnvironment env) : ControllerBase
{
    [HttpPost("api/coupons/check")]
    public async Task<ActionResult<CouponCheckResult>> Check(CouponCheckDto dto)
    {
        var code = (dto.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length == 0) return BadRequest(new { message = "Kupon kodunu yazın" });
        var coupon = await db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == code);
        var (discount, error) = CouponMath.Apply(coupon, dto.Subtotal);
        if (error is not null) return BadRequest(new { message = error });
        return new CouponCheckResult(coupon!.Code, coupon.Description, discount);
    }

    [Authorize]
    [HttpGet("api/orders")]
    public async Task<ActionResult<List<OrderDto>>> Mine()
    {
        var uid = User.GetUserId();
        var orders = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.User)
            .Where(o => o.UserId == uid)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
        foreach (var order in orders.Where(o => o.PaymentMethod == "card" && o.PaymentStatus == PaymentStatuses.Unpaid))
            await payments.ReconcileAsync(order);
        return orders.Select(CatalogMap.Order).ToList();
    }

    [Authorize]
    [HttpGet("api/orders/{id:int}")]
    public async Task<ActionResult<OrderDto>> One(int id)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.User).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound(new { message = "Sifariş tapılmadı" });
        if (order.UserId != User.GetUserId() && !User.IsInRole("Admin"))
            return StatusCode(403, new { message = "Bu sifariş sizə aid deyil" });
        await payments.ReconcileAsync(order);
        return CatalogMap.Order(order);
    }

    [Authorize]
    [HttpPost("api/orders")]
    public async Task<ActionResult<CheckoutResultDto>> Checkout(CheckoutDto dto)
    {
        var name = (dto.FullName ?? "").Trim();
        var phone = (dto.Phone ?? "").Trim();
        var city = (dto.City ?? "").Trim();
        var address = (dto.Address ?? "").Trim();
        var method = (dto.PaymentMethod ?? "").Trim().ToLowerInvariant();
        if (name.Length < 2 || phone.Length < 7 || city.Length < 2 || address.Length < 5)
            return BadRequest(new { message = "Çatdırılma məlumatlarını tam yazın" });
        if (method is not ("cod" or "card"))
            return BadRequest(new { message = "Ödəniş üsulu yanlışdır" });
        if (method == "card" && !stripe.Ready)
            return BadRequest(new { message = "Kart ödənişi üçün Stripe açarı hələ əlavə edilməyib" });

        var uid = User.GetUserId();
        var buyer = await db.Users.AsNoTracking().FirstAsync(u => u.Id == uid);
        await using var tx = await db.Database.BeginTransactionAsync();

        var lines = await db.CartItems.Include(c => c.Product).Where(c => c.UserId == uid).ToListAsync();
        if (lines.Count == 0) return BadRequest(new { message = "Səbət boşdur" });

        foreach (var line in lines)
        {
            if (!line.Product.IsActive) return BadRequest(new { message = $"{line.Product.Name} artıq satışda deyil" });
            if (line.Quantity > line.Product.Stock) return BadRequest(new { message = $"{line.Product.Name} üçün stok kifayət etmir" });
        }

        var subtotal = lines.Sum(l => l.Product.Price * l.Quantity);
        decimal discount = 0;
        Coupon? coupon = null;
        var code = (dto.CouponCode ?? "").Trim().ToUpperInvariant();
        if (code.Length > 0)
        {
            coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Code == code);
            var applied = CouponMath.Apply(coupon, subtotal);
            if (applied.Error is not null) return BadRequest(new { message = applied.Error });
            discount = applied.Discount;
        }

        var shipping = ShopRules.ShippingFor(lines.Select(l => (l.Product.ShippingFee, l.Quantity)));
        var order = new Order
        {
            Number = await NextNumber(),
            UserId = uid,
            Status = method == "card" ? OrderStatuses.AwaitingPayment : OrderStatuses.Pending,
            Subtotal = subtotal,
            Discount = discount,
            Shipping = shipping,
            Total = subtotal - discount + shipping,
            CouponCode = coupon?.Code,
            PaymentMethod = method,
            PaymentStatus = method == "card" ? PaymentStatuses.Unpaid : PaymentStatuses.Cod,
            FullName = name,
            Phone = phone,
            City = city,
            Address = address,
            Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim()
        };

        foreach (var line in lines)
        {
            line.Product.Stock -= line.Quantity;
            order.Items.Add(new OrderItem
            {
                ProductId = line.ProductId,
                ProductName = line.Product.Name,
                ImageUrl = line.Product.ImageUrl,
                UnitPrice = line.Product.Price,
                Quantity = line.Quantity
            });
        }
        if (coupon is not null) coupon.UsedCount += 1;

        db.Orders.Add(order);
        db.CartItems.RemoveRange(lines);
        await db.SaveChangesAsync();

        string? checkoutUrl = null;
        if (method == "card")
        {
            try
            {
                var session = await stripe.CreateSessionAsync(order, buyer.Email, ClientOrigin());
                order.StripeSessionId = session.Id;
                checkoutUrl = session.Url;
                await db.SaveChangesAsync();
            }
            catch (Stripe.StripeException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = StripeMessage(ex) });
            }
        }

        await tx.CommitAsync();

        var created = await db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.User).FirstAsync(o => o.Id == order.Id);
        return new CheckoutResultDto(CatalogMap.Order(created), checkoutUrl);
    }

    [Authorize]
    [HttpPost("api/orders/{id:int}/pay")]
    public async Task<ActionResult<PayLinkDto>> Pay(int id)
    {
        if (!stripe.Ready)
            return BadRequest(new { message = "Kart ödənişi üçün Stripe açarı hələ əlavə edilməyib" });

        var order = await db.Orders.Include(o => o.Items).Include(o => o.User).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound(new { message = "Sifariş tapılmadı" });
        if (order.UserId != User.GetUserId())
            return StatusCode(403, new { message = "Bu sifariş sizə aid deyil" });
        if (order.PaymentMethod != "card" || order.PaymentStatus == PaymentStatuses.Paid)
            return BadRequest(new { message = "Bu sifariş üçün kart ödənişi tələb olunmur" });
        if (order.Status == OrderStatuses.Cancelled)
            return BadRequest(new { message = "Ləğv edilmiş sifariş ödənilə bilməz" });
        await payments.ReconcileAsync(order);
        if (order.PaymentStatus == PaymentStatuses.Paid)
            return BadRequest(new { message = "Bu sifariş artıq ödənilib" });
        if (order.Status == OrderStatuses.Cancelled)
            return BadRequest(new { message = "Ləğv edilmiş sifariş ödənilə bilməz" });

        try
        {
            var session = await stripe.CreateSessionAsync(order, order.User.Email, ClientOrigin());
            order.StripeSessionId = session.Id;
            order.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return new PayLinkDto(session.Url);
        }
        catch (Stripe.StripeException ex)
        {
            return BadRequest(new { message = StripeMessage(ex) });
        }
    }

    [Authorize]
    [HttpPost("api/orders/{id:int}/cancel-unpaid")]
    public async Task<ActionResult<OrderDto>> CancelUnpaid(int id)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound(new { message = "Sifariş tapılmadı" });
        if (order.UserId != User.GetUserId() && !User.IsInRole("Admin"))
            return StatusCode(403, new { message = "Bu sifariş sizə aid deyil" });

        await payments.ReconcileAsync(order);
        if (order.PaymentStatus == PaymentStatuses.Paid)
            return CatalogMap.Order(order);
        if (order.PaymentMethod != "card" || order.PaymentStatus != PaymentStatuses.Unpaid)
            return BadRequest(new { message = "Bu sifariş üçün ödəniş ləğvi tələb olunmur" });

        await payments.CancelUnpaidAsync(order, expireSession: true);
        var fresh = await db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.User)
            .FirstAsync(o => o.Id == order.Id);
        return CatalogMap.Order(fresh);
    }

    private string? ClientOrigin()
    {
        var origin = Request.Headers.Origin.ToString();
        if (!string.IsNullOrWhiteSpace(origin)) return origin;
        var referer = Request.Headers.Referer.ToString();
        return Uri.TryCreate(referer, UriKind.Absolute, out var uri)
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;
    }

    private string StripeMessage(Stripe.StripeException ex) =>
        env.IsDevelopment()
            ? $"Kart ödənişi açıla bilmədi: {ex.StripeError?.Message ?? ex.Message}"
            : "Kart ödənişi açıla bilmədi. Bir az sonra yenidən cəhd edin.";

    private async Task<string> NextNumber()
    {
        for (var i = 0; i < 8; i++)
        {
            var number = $"SM-{DateTime.UtcNow:yy}{Random.Shared.Next(10000, 99999)}";
            if (!await db.Orders.AnyAsync(o => o.Number == number)) return number;
        }
        return $"SM-{DateTime.UtcNow:yyMMddHHmmss}";
    }
}
