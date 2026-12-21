using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartMicApplication.Data;
using SmartMicApplication.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton<JwtTokenService>();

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
    });
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddPolicy("client", policy =>
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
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

app.UseCors("client");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
