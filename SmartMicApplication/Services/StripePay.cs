using SmartMicApplication.Models;
using Stripe;
using Stripe.Checkout;

namespace SmartMicApplication.Services;

public class StripePay(IConfiguration config)
{
    public string SecretKey => (config["Stripe:SecretKey"] ?? "").Trim();
    public string PublishableKey => (config["Stripe:PublishableKey"] ?? "").Trim();
    public string WebhookSecret => (config["Stripe:WebhookSecret"] ?? "").Trim();
    public string ClientUrl => (config["Stripe:ClientUrl"] ?? "http://localhost:5173").Trim().TrimEnd('/');
    public bool Ready => SecretKey.StartsWith("sk_", StringComparison.Ordinal);

    public async Task<Session> CreateSessionAsync(Order order, string? email, string? clientUrl = null)
    {
        StripeConfiguration.ApiKey = SecretKey;
        var baseUrl = ResolveClientUrl(clientUrl);
        var options = new SessionCreateOptions
        {
            Mode = "payment",
            SuccessUrl = $"{baseUrl}/checkout/success?session_id={{CHECKOUT_SESSION_ID}}",
            CancelUrl = $"{baseUrl}/account/orders/{order.Id}?pay=cancel",
            ClientReferenceId = order.Id.ToString(),
            ExpiresAt = DateTime.UtcNow.AddMinutes(31),
            CustomerEmail = string.IsNullOrWhiteSpace(email) ? null : email,
            Locale = "auto",
            AllowedPaymentMethodTypes = ["card"],
            Metadata = new Dictionary<string, string>
            {
                ["orderId"] = order.Id.ToString(),
                ["orderNumber"] = order.Number
            },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "azn",
                        UnitAmount = ToMinor(order.Total),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"SmartMix {order.Number}"
                        }
                    }
                }
            ]
        };
        return await new SessionService().CreateAsync(options);
    }

    public async Task<Session> GetSessionAsync(string sessionId)
    {
        StripeConfiguration.ApiKey = SecretKey;
        return await new SessionService().GetAsync(sessionId);
    }

    public async Task ExpireSessionAsync(string sessionId)
    {
        StripeConfiguration.ApiKey = SecretKey;
        await new SessionService().ExpireAsync(sessionId);
    }

    public static long ToMinor(decimal total) =>
        (long)Math.Round(total * 100m, MidpointRounding.AwayFromZero);

    public string ResolveClientUrl(string? requested)
    {
        var candidate = (requested ?? "").Trim().TrimEnd('/');
        return IsAllowedClientUrl(candidate, ClientUrl) ? candidate : ClientUrl;
    }

    public static bool IsAllowedClientUrl(string? url, string? configuredClientUrl = null)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme is not ("http" or "https")) return false;
        if (Uri.TryCreate(configuredClientUrl, UriKind.Absolute, out var configured)
            && string.Equals(uri.GetLeftPart(UriPartial.Authority), configured.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
            return true;
        if (uri.Port != 5173) return false;
        if (uri.Host is "localhost" or "127.0.0.1") return true;
        if (!System.Net.IPAddress.TryParse(uri.Host, out var ip)) return false;
        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return false;
        var bytes = ip.GetAddressBytes();
        return bytes[0] == 10
            || (bytes[0] == 192 && bytes[1] == 168)
            || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31);
    }
}
