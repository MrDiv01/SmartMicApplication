using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SmartMicApplication.Models;

namespace SmartMicApplication.Services;

public static class PasswordHasher
{
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 3) return false;
        var salt = Convert.FromBase64String(parts[1]);
        var hash = Convert.FromBase64String(parts[2]);
        var test = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(hash, test);
    }
}

public class JwtTokenService(IConfiguration config)
{
    public string Create(AppUser user)
    {
        var jwt = config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role)
            ],
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class CouponMath
{
    public static (decimal Discount, string? Error) Apply(Coupon? coupon, decimal subtotal)
    {
        if (coupon is null) return (0, "Kupon tapılmadı");
        if (!coupon.IsActive) return (0, "Kupon aktiv deyil");
        if (coupon.ExpiresAt is not null && coupon.ExpiresAt < DateTime.UtcNow) return (0, "Kuponun vaxtı bitib");
        if (coupon.UsageLimit is not null && coupon.UsedCount >= coupon.UsageLimit) return (0, "Kupon limiti dolub");
        if (subtotal < coupon.MinOrder) return (0, $"Minimum sifariş məbləği {coupon.MinOrder:0.##} ₼");
        var discount = coupon.Type == "fixed"
            ? coupon.Value
            : Math.Round(subtotal * coupon.Value / 100m, 2, MidpointRounding.AwayFromZero);
        if (discount > subtotal) discount = subtotal;
        if (discount < 0) discount = 0;
        return (discount, null);
    }
}
