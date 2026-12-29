using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using Stripe.Checkout;

namespace SmartMicApplication.Services;

public class OrderPayments(AppDbContext db, StripePay stripe, ILogger<OrderPayments> log)
{
    public async Task ReconcileAsync(Order order)
    {
        if (order.PaymentMethod != "card" || order.PaymentStatus == PaymentStatuses.Paid)
            return;
        if (string.IsNullOrWhiteSpace(order.StripeSessionId) || !stripe.Ready)
        {
            if (order.Status != OrderStatuses.Cancelled && order.CreatedAt < DateTime.UtcNow.AddMinutes(-35))
                await CancelUnpaidAsync(order, expireSession: false);
            return;
        }

        Session session;
        try
        {
            session = await stripe.GetSessionAsync(order.StripeSessionId);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Stripe sessiyası oxunmadı: {Order}", order.Number);
            return;
        }

        if (IsPaid(session, order))
        {
            await MarkPaidAsync(order, session.Id);
            return;
        }

        if (session.Status is "expired" || order.Status == OrderStatuses.Cancelled)
        {
            if (order.Status != OrderStatuses.Cancelled)
                await CancelUnpaidAsync(order, expireSession: false);
        }
    }

    public async Task ReconcileOpenAsync()
    {
        var open = await db.Orders
            .Include(o => o.Items)
            .Where(o => o.PaymentMethod == "card" && o.PaymentStatus == PaymentStatuses.Unpaid && o.Status != OrderStatuses.Cancelled)
            .OrderBy(o => o.CreatedAt)
            .Take(40)
            .ToListAsync();

        foreach (var order in open)
            await ReconcileAsync(order);
    }

    public async Task<bool> TryMarkPaidAsync(Order order, Session session)
    {
        if (!IsPaid(session, order)) return false;
        await MarkPaidAsync(order, session.Id);
        return true;
    }

    public async Task MarkPaidAsync(Order order, string sessionId)
    {
        if (order.PaymentStatus == PaymentStatuses.Paid) return;

        if (order.Status == OrderStatuses.Cancelled)
        {
            foreach (var item in order.Items)
            {
                var product = await db.Products.FirstAsync(p => p.Id == item.ProductId);
                if (product.Stock < item.Quantity)
                    throw new InvalidOperationException($"{product.Name} üçün stok çatmır");
                product.Stock -= item.Quantity;
            }
            order.Status = OrderStatuses.Pending;
        }
        else if (order.Status == OrderStatuses.AwaitingPayment)
        {
            order.Status = OrderStatuses.Pending;
        }

        order.PaymentStatus = PaymentStatuses.Paid;
        order.StripeSessionId = sessionId;
        order.PaidAt ??= DateTime.UtcNow;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task CancelUnpaidAsync(Order order, bool expireSession)
    {
        if (order.PaymentMethod != "card" || order.PaymentStatus == PaymentStatuses.Paid)
            return;
        if (order.Status == OrderStatuses.Cancelled) return;

        if (expireSession && !string.IsNullOrWhiteSpace(order.StripeSessionId) && stripe.Ready)
        {
            try
            {
                var session = await stripe.GetSessionAsync(order.StripeSessionId);
                if (IsPaid(session, order))
                {
                    await MarkPaidAsync(order, session.Id);
                    return;
                }
                if (session.Status == "open")
                    await stripe.ExpireSessionAsync(session.Id);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "Stripe sessiyası bağlanmadı: {Order}", order.Number);
            }
        }

        foreach (var item in order.Items)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId);
            if (product is not null) product.Stock += item.Quantity;

            if (product is null || !product.IsActive) continue;
            var line = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == order.UserId && c.ProductId == item.ProductId);
            var next = Math.Min(product.Stock, (line?.Quantity ?? 0) + item.Quantity);
            if (next < 1) continue;
            if (line is null) db.CartItems.Add(new CartItem { UserId = order.UserId, ProductId = item.ProductId, Quantity = next });
            else line.Quantity = next;
        }

        if (!string.IsNullOrWhiteSpace(order.CouponCode))
        {
            var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Code == order.CouponCode);
            if (coupon is not null && coupon.UsedCount > 0) coupon.UsedCount -= 1;
        }

        order.Status = OrderStatuses.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public static bool IsPaid(Session session, Order order)
    {
        if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
            return false;
        if (!string.Equals(session.Currency, "azn", StringComparison.OrdinalIgnoreCase))
            return false;
        if (session.AmountTotal != StripePay.ToMinor(order.Total))
            return false;

        var orderId = order.Id.ToString();
        if (string.Equals(session.ClientReferenceId, orderId, StringComparison.Ordinal))
            return true;
        if (session.Metadata is not null && session.Metadata.TryGetValue("orderId", out var meta) && meta == orderId)
            return true;
        return string.Equals(order.StripeSessionId, session.Id, StringComparison.Ordinal);
    }
}

public class UnpaidOrderSweeper(IServiceScopeFactory scopes, ILogger<UnpaidOrderSweeper> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var payments = scope.ServiceProvider.GetRequiredService<OrderPayments>();
                await payments.ReconcileOpenAsync();
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "Ödənilməmiş sifarişlər yoxlanılmadı");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
