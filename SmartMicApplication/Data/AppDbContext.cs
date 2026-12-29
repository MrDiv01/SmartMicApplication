using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Models;

namespace SmartMicApplication.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.Email).HasMaxLength(180);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.Role).HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Slug).HasMaxLength(80);
            e.Property(x => x.Icon).HasMaxLength(40);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<Brand>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Slug).HasMaxLength(80);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(180);
            e.Property(x => x.Slug).HasMaxLength(200);
            e.Property(x => x.Sku).HasMaxLength(40);
            e.Property(x => x.ShortDescription).HasMaxLength(400);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.ImageUrl).HasMaxLength(500);
            e.Property(x => x.Badge).HasMaxLength(40);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Sku).IsUnique();
        });

        modelBuilder.Entity<Banner>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(160);
            e.Property(x => x.Subtitle).HasMaxLength(300);
            e.Property(x => x.Cta).HasMaxLength(40);
            e.Property(x => x.ImageUrl).HasMaxLength(500);
            e.Property(x => x.LinkUrl).HasMaxLength(300);
        });

        modelBuilder.Entity<Announcement>(e =>
        {
            e.Property(x => x.Message).HasMaxLength(240);
            e.Property(x => x.Tone).HasMaxLength(20);
        });

        modelBuilder.Entity<Coupon>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(40);
            e.Property(x => x.Description).HasMaxLength(200);
            e.Property(x => x.Type).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<CartItem>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
        });

        modelBuilder.Entity<WishlistItem>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(24);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.CouponCode).HasMaxLength(40);
            e.Property(x => x.PaymentMethod).HasMaxLength(20);
            e.Property(x => x.PaymentStatus).HasMaxLength(20);
            e.Property(x => x.StripeSessionId).HasMaxLength(120);
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.City).HasMaxLength(80);
            e.Property(x => x.Address).HasMaxLength(300);
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasIndex(x => x.Number).IsUnique();
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(x => x.ProductName).HasMaxLength(180);
            e.Property(x => x.ImageUrl).HasMaxLength(500);
        });

        modelBuilder.Entity<Review>(e =>
        {
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
        });

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
        {
            if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
            {
                property.SetPrecision(18);
                property.SetScale(2);
            }
        }

        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;

        modelBuilder.Entity<OrderItem>()
            .HasOne(i => i.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
