using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartMicApplication.Data;
using SmartMicApplication.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<StripePay>();
builder.Services.AddScoped<OrderPayments>();
builder.Services.AddHostedService<UnpaidOrderSweeper>();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("nominatim", client =>
{
    client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("SmartMixCheckout/1.0 (local storefront)");
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("az");
    client.Timeout = TimeSpan.FromSeconds(12);
});

var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = System.Security.Claims.ClaimTypes.Name
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(idText, out var id))
                {
                    context.Fail("invalid");
                    return;
                }
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
                if (user is null || !user.IsActive) context.Fail("inactive");
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var configuredClientUrl = builder.Configuration["Stripe:ClientUrl"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("client", policy =>
        policy.SetIsOriginAllowed(origin => StripePay.IsAllowedClientUrl(origin, configuredClientUrl))
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SmartMix");
    try
    {
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('Users', 'NotifyOrders') IS NULL
                ALTER TABLE Users ADD NotifyOrders bit NOT NULL CONSTRAINT DF_Users_NotifyOrders DEFAULT 1;
            IF COL_LENGTH('Users', 'NotifyDeals') IS NULL
                ALTER TABLE Users ADD NotifyDeals bit NOT NULL CONSTRAINT DF_Users_NotifyDeals DEFAULT 0;
            IF COL_LENGTH('Users', 'NotifyStock') IS NULL
                ALTER TABLE Users ADD NotifyStock bit NOT NULL CONSTRAINT DF_Users_NotifyStock DEFAULT 1;
            IF COL_LENGTH('Orders', 'PaymentStatus') IS NULL
                ALTER TABLE Orders ADD PaymentStatus nvarchar(20) NOT NULL CONSTRAINT DF_Orders_PaymentStatus DEFAULT 'cod';
            IF COL_LENGTH('Orders', 'StripeSessionId') IS NULL
                ALTER TABLE Orders ADD StripeSessionId nvarchar(120) NULL;
            IF COL_LENGTH('Products', 'ShippingFee') IS NULL
                ALTER TABLE Products ADD ShippingFee decimal(18,2) NOT NULL CONSTRAINT DF_Products_ShippingFee DEFAULT 8.90;
            IF COL_LENGTH('Orders', 'PaidAt') IS NULL
                ALTER TABLE Orders ADD PaidAt datetime2 NULL;
            """);
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE Orders
            SET Status = 'AwaitingPayment'
            WHERE PaymentMethod = 'card' AND PaymentStatus = 'unpaid' AND Status = 'Pending';
            """);
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('Orders', 'PaymentStatus') IS NOT NULL
                UPDATE Orders SET PaymentStatus = 'paid' WHERE PaymentMethod = 'card' AND PaymentStatus = 'cod';
            IF COL_LENGTH('Orders', 'PaidAt') IS NOT NULL
                UPDATE Orders SET PaidAt = UpdatedAt WHERE PaymentStatus = 'paid' AND PaidAt IS NULL;
            UPDATE Announcements SET Message = N'Çatdırılma haqqı hər məhsul üçün ayrıca hesablanır'
                WHERE Message = N'150 ₼ və üzəri sifarişlərdə Bakı daxilində pulsuz çatdırılma';
            UPDATE Banners SET Subtitle = N'ANC qulaqlıqlarda SMART10 kodu ilə əlavə endirim. Çatdırılma haqqı məhsul səhifəsində göstərilir.'
                WHERE Subtitle LIKE N'%150 ₼-dən yuxarı çatdırılma pulsuzdur%';
            """);
        await DbSeeder.SeedAsync(db);
        log.LogInformation("SmartMixDb hazırdır (localhost\\SQLEXPRESS).");
    }
    catch (Exception ex)
    {
        log.LogCritical(ex, "SQL Server bağlantısı alınmadı. SSMS-də localhost\\SQLEXPRESS işlədiyini yoxlayın.");
        throw;
    }
}

app.Use(async (ctx, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var log = ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SmartMix");
        log.LogError(ex, "Gözlənilməz xəta");
        if (ctx.Response.HasStarted) throw;
        ctx.Response.StatusCode = 500;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            message = app.Environment.IsDevelopment() ? ex.Message : "Server xətası. Bir az sonra yenidən cəhd edin."
        }));
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors("client");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();
