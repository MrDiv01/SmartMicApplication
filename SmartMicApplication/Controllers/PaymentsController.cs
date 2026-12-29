using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;
using Stripe;
using Stripe.Checkout;

namespace SmartMicApplication.Controllers;

[ApiController]
public class PaymentsController(AppDbContext db, StripePay stripe, OrderPayments payments) : ControllerBase
{
    [HttpGet("api/payments/config")]
    public ActionResult<PaymentConfigDto> Config() =>
        new PaymentConfigDto(stripe.Ready, stripe.Ready ? stripe.PublishableKey : null);

    [Authorize]
    [HttpPost("api/payments/confirm")]
    public async Task<ActionResult<OrderDto>> Confirm(ConfirmPaymentDto dto)
    {
        var sessionId = (dto.SessionId ?? "").Trim();
        if (sessionId.Length < 8) return BadRequest(new { message = "Ödəniş sessiyası tapılmadı" });
        if (!stripe.Ready) return BadRequest(new { message = "Kart ödənişi üçün Stripe açarı hələ əlavə edilməyib" });

        Session session;
        try
        {
            session = await stripe.GetSessionAsync(sessionId);
        }
        catch (StripeException)
        {
            return BadRequest(new { message = "Ödəniş sessiyası yoxlanıla bilmədi" });
        }

        var order = await FindOrder(session);
        if (order is null) return NotFound(new { message = "Sifariş tapılmadı" });
        if (order.UserId != User.GetUserId() && !User.IsInRole("Admin"))
            return StatusCode(403, new { message = "Bu sifariş sizə aid deyil" });

        if (!await payments.TryMarkPaidAsync(order, session))
            return BadRequest(new { message = "Ödəniş hələ tamamlanmayıb" });

        var fresh = await db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.User)
            .FirstAsync(o => o.Id == order.Id);
        return CatalogMap.Order(fresh);
    }

    [HttpPost("api/payments/webhook")]
    public async Task<IActionResult> Webhook()
    {
        if (string.IsNullOrWhiteSpace(stripe.WebhookSecret) || !stripe.Ready)
            return BadRequest(new { message = "Webhook açarı yoxdur" });

        var json = await new StreamReader(Request.Body).ReadToEndAsync();
        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"], stripe.WebhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException)
        {
            return BadRequest(new { message = "Webhook imzası yanlışdır" });
        }

        if (stripeEvent.Type is not ("checkout.session.completed" or "checkout.session.async_payment_succeeded" or "checkout.session.expired" or "checkout.session.async_payment_failed"))
            return Ok(new { received = true });

        using var doc = JsonDocument.Parse(json);
        var sessionId = doc.RootElement.GetProperty("data").GetProperty("object").GetProperty("id").GetString();
        if (string.IsNullOrWhiteSpace(sessionId)) return Ok(new { received = true });

        var session = await stripe.GetSessionAsync(sessionId);
        var order = await FindOrder(session);
        if (order is null) return Ok(new { received = true });

        if (stripeEvent.Type is "checkout.session.expired" or "checkout.session.async_payment_failed")
        {
            if (order.PaymentStatus != PaymentStatuses.Paid)
                await payments.CancelUnpaidAsync(order, expireSession: false);
            return Ok(new { received = true });
        }

        await payments.TryMarkPaidAsync(order, session);
        return Ok(new { received = true });
    }

    private async Task<Order?> FindOrder(Session session)
    {
        if (int.TryParse(session.ClientReferenceId, out var id))
        {
            var byId = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
            if (byId is not null) return byId;
        }
        if (session.Metadata is not null && session.Metadata.TryGetValue("orderId", out var meta) && int.TryParse(meta, out var metaId))
        {
            var byMeta = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == metaId);
            if (byMeta is not null) return byMeta;
        }
        if (!string.IsNullOrWhiteSpace(session.Id))
            return await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.StripeSessionId == session.Id);
        return null;
    }
}
