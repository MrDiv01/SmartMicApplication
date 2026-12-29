using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SmartMicApplication.Data;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, JwtTokenService tokens, IMemoryCache cache) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterDto dto)
    {
        var name = (dto.FullName ?? "").Trim();
        var email = (dto.Email ?? "").Trim().ToLowerInvariant();
        var password = dto.Password ?? "";
        if (name.Length < 2) return BadRequest(new { message = "Adınızı yazın" });
        if (!email.Contains('@') || email.Length < 6) return BadRequest(new { message = "Email yanlışdır" });
        if (password.Length < 8) return BadRequest(new { message = "Şifrə ən az 8 simvol olmalıdır" });
        if (TooMany($"reg:{ClientIp()}", 8, TimeSpan.FromMinutes(15)))
            return StatusCode(429, new { message = "Çox sayda cəhd. Bir az sonra yenidən yoxlayın." });
        Hit($"reg:{ClientIp()}", TimeSpan.FromMinutes(15));
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Bu email artıq qeydiyyatdadır" });

        var user = new AppUser
        {
            FullName = name,
            Email = email,
            PasswordHash = PasswordHasher.Hash(password),
            Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim(),
            Role = "Customer"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return new AuthResponse(tokens.Create(user), CatalogMap.User(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginDto dto)
    {
        var email = (dto.Email ?? "").Trim().ToLowerInvariant();
        var gate = $"login:{ClientIp()}:{email}";
        if (TooMany(gate, 8, TimeSpan.FromMinutes(10)))
            return StatusCode(429, new { message = "Çox sayda cəhd. Bir az sonra yenidən yoxlayın." });
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !PasswordHasher.Verify(dto.Password ?? "", user.PasswordHash))
        {
            Hit(gate, TimeSpan.FromMinutes(10));
            return Unauthorized(new { message = "Email və ya şifrə yanlışdır" });
        }
        if (!user.IsActive) return Unauthorized(new { message = "Hesab dondurulub" });
        return new AuthResponse(tokens.Create(user), CatalogMap.User(user));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == User.GetUserId());
        if (user is null) return Unauthorized(new { message = "Sessiya bitib" });
        return CatalogMap.User(user);
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<UserDto>> Update(ProfileDto dto)
    {
        var user = await db.Users.FirstAsync(u => u.Id == User.GetUserId());
        var name = (dto.FullName ?? "").Trim();
        if (name.Length < 2) return BadRequest(new { message = "Adınızı yazın" });
        user.FullName = name;
        user.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        await db.SaveChangesAsync();
        return CatalogMap.User(user);
    }

    [Authorize]
    [HttpPut("settings")]
    public async Task<ActionResult<UserDto>> Settings(SettingsDto dto)
    {
        var user = await db.Users.FirstAsync(u => u.Id == User.GetUserId());
        user.NotifyOrders = dto.NotifyOrders;
        user.NotifyDeals = dto.NotifyDeals;
        user.NotifyStock = dto.NotifyStock;
        await db.SaveChangesAsync();
        return CatalogMap.User(user);
    }

    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> Password(PasswordDto dto)
    {
        var user = await db.Users.FirstAsync(u => u.Id == User.GetUserId());
        if (!PasswordHasher.Verify(dto.Current ?? "", user.PasswordHash))
            return BadRequest(new { message = "Cari şifrə yanlışdır" });
        if ((dto.Next ?? "").Length < 8) return BadRequest(new { message = "Yeni şifrə ən az 8 simvol olmalıdır" });
        user.PasswordHash = PasswordHasher.Hash(dto.Next!);
        await db.SaveChangesAsync();
        return Ok(new { message = "Şifrə yeniləndi" });
    }

    private string ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private bool TooMany(string key, int limit, TimeSpan window)
    {
        var count = cache.Get<int?>(key) ?? 0;
        return count >= limit;
    }

    private void Hit(string key, TimeSpan window)
    {
        var count = cache.Get<int?>(key) ?? 0;
        cache.Set(key, count + 1, window);
    }
}
