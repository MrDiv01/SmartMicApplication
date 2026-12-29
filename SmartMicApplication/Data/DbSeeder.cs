using Microsoft.EntityFrameworkCore;
using SmartMicApplication.Models;
using SmartMicApplication.Services;

namespace SmartMicApplication.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await RepairBrokenImagesAsync(db);
        if (await db.Users.AnyAsync()) return;

        var categories = new List<Category>
        {
            new() { Name = "Smartfonlar", Slug = "smartfonlar", Icon = "phone", SortOrder = 1 },
            new() { Name = "Noutbuklar", Slug = "noutbuklar", Icon = "laptop", SortOrder = 2 },
            new() { Name = "Audio", Slug = "audio", Icon = "audio", SortOrder = 3 },
            new() { Name = "Geyilən texnologiya", Slug = "geyilen", Icon = "watch", SortOrder = 4 },
            new() { Name = "TV və ekran", Slug = "ekranlar", Icon = "tv", SortOrder = 5 },
            new() { Name = "Planşetlər", Slug = "plansetler", Icon = "tablet", SortOrder = 6 },
            new() { Name = "Foto", Slug = "foto", Icon = "camera", SortOrder = 7 },
            new() { Name = "Aksesuarlar", Slug = "aksesuarlar", Icon = "accessory", SortOrder = 8 }
        };
        var brands = new List<Brand>
        {
            new() { Name = "Apple", Slug = "apple" },
            new() { Name = "Samsung", Slug = "samsung" },
            new() { Name = "Xiaomi", Slug = "xiaomi" },
            new() { Name = "Dell", Slug = "dell" },
            new() { Name = "ASUS", Slug = "asus" },
            new() { Name = "Sony", Slug = "sony" },
            new() { Name = "Bose", Slug = "bose" },
            new() { Name = "LG", Slug = "lg" },
            new() { Name = "Canon", Slug = "canon" },
            new() { Name = "Logitech", Slug = "logitech" },
            new() { Name = "SmartMix", Slug = "smartmix" }
        };
        db.Categories.AddRange(categories);
        db.Brands.AddRange(brands);
        await db.SaveChangesAsync();

        var cat = categories.ToDictionary(c => c.Slug);
        var brand = brands.ToDictionary(b => b.Slug);

        Product P(string name, string slug, string brandSlug, string catSlug, decimal price, decimal? compare,
            int stock, bool featured, string badge, string photo, string shortDesc, string desc, SpecDto[] specs, int daysAgo) =>
            new()
            {
                Name = name,
                Slug = slug,
                Sku = "SM-TMP",
                BrandId = brand[brandSlug].Id,
                CategoryId = cat[catSlug].Id,
                Price = price,
                CompareAtPrice = compare,
                ShippingFee = 8.90m,
                Stock = stock,
                IsFeatured = featured,
                Badge = badge,
                ImageUrl = $"https://images.unsplash.com/{photo}?auto=format&fit=crop&w=1400&q=80",
                ShortDescription = shortDesc,
                Description = desc,
                SpecsJson = CatalogMap.WriteSpecs(specs),
                CreatedAt = DateTime.UtcNow.AddDays(-daysAgo)
            };

        var products = new List<Product>
        {
            P("iPhone 16 Pro 256GB", "iphone-16-pro-256", "apple", "smartfonlar", 2499, 2799, 18, true, "Hit",
                "photo-1726587912121-ea21fcc57ff8",
                "Titan korpus, A18 Pro və studiya səviyyəli kamera.",
                "SmartMix seçimi: gündəlik sürət, gecə çəkilişi və bütün gün davam edən batareya. 256GB yaddaş foto və video arxivi üçün rahatdır.",
                [new("Ekran", "6.3\" OLED 120Hz"), new("Çip", "A18 Pro"), new("Yaddaş", "256GB"), new("Kamera", "48MP əsas")], 2),
            P("Samsung Galaxy S25 Ultra", "galaxy-s25-ultra", "samsung", "smartfonlar", 2299, null, 22, true, "Yeni",
                "photo-1610945415295-d9bbf067e59c",
                "S Pen, 200MP kamera və böyük parlaq ekran.",
                "Qeydlər, gecə çəkilişi və çoxpəncərəli iş üçün nəzərdə tutulub. Titanium çərçivə əldə yüngül, masada isə ciddi görünür.",
                [new("Ekran", "6.9\" Dynamic AMOLED"), new("Kamera", "200MP"), new("S Pen", "Var"), new("Yaddaş", "256GB")], 1),
            P("Xiaomi 15 Pro", "xiaomi-15-pro", "xiaomi", "smartfonlar", 1499, 1699, 30, false, "",
                "photo-1511707171634-5f897ff02aa9",
                "Leica rəngi, sürətli doldurma, ağıllı qiymət.",
                "Flaggman hissini daha sakit qiymətə istəyənlər üçün. Ekran parlaqdır, 90W doldurma səhər rituallarını qısaldır.",
                [new("Ekran", "6.7\" LTPO"), new("Doldurma", "90W"), new("Yaddaş", "256GB"), new("Kamera", "Leica üçlü")], 6),
            P("MacBook Pro 14 M4", "macbook-pro-14-m4", "apple", "noutbuklar", 4299, null, 8, true, "Hit",
                "photo-1517336714731-489689fd1ca8",
                "Səssiz güc. Montaj, kod və dizayn bir batareyada.",
                "Liquid Retina XDR ekran və M4 çip uzun renderləri soyutma səsi olmadan aparır. 16GB yaddaş gündəlik peşəkar iş üçündür.",
                [new("Çip", "Apple M4"), new("RAM", "16GB"), new("SSD", "512GB"), new("Ekran", "14.2\" XDR")], 4),
            P("Dell XPS 14", "dell-xps-14", "dell", "noutbuklar", 2899, 3199, 11, false, "",
                "photo-1593642632823-8f785ba67e45",
                "İncə alüminium, OLED ekran, Windows üçün təmiz seçim.",
                "Ofis, təqdimat və yüngül yaradıcılıq işləri. Klaviatura dəqiqdir, izlər barmaq izi oxuyucusu ilə açılır.",
                [new("CPU", "Intel Core Ultra 7"), new("RAM", "16GB"), new("SSD", "512GB"), new("Ekran", "14\" OLED")], 9),
            P("ASUS ROG Zephyrus G14", "rog-zephyrus-g14", "asus", "noutbuklar", 3599, null, 6, true, "",
                "photo-1603302576837-37561b2e2302",
                "Oyun və 3D üçün nazik maşın.",
                "RTX qrafika, 165Hz ekran və gün ərzində daşına bilən çəki. Axşam oyun, gündüz iş.",
                [new("GPU", "RTX 4060"), new("RAM", "32GB"), new("Ekran", "14\" 165Hz"), new("SSD", "1TB")], 3),
            P("Sony WH-1000XM6", "sony-wh-1000xm6", "sony", "audio", 499, 599, 40, true, "Hit",
                "photo-1546435770-a3e426bf472b",
                "Şəhər səsini söndürən qulaqlıq.",
                "Metro, ofis və uçuş üçün. 30 saat batareya, yumşaq ambüsur və təmiz vokal.",
                [new("Tip", "Qapalı, ANC"), new("Batareya", "30 saat"), new("Kodek", "LDAC"), new("Çəki", "250q")], 5),
            P("Bose QuietComfort Ultra", "bose-qc-ultra", "bose", "audio", 549, null, 25, false, "",
                "photo-1505740420928-5e560c06d30e",
                "Günboyu rahatlıq, immersiv səs.",
                "Uzun zənglər və playlistlər üçün yastıq kimi oturuş. ANC sakit ofis yaradır.",
                [new("Tip", "ANC"), new("Batareya", "24 saat"), new("Bağlantı", "Bluetooth 5.3"), new("Mikrofon", "3")], 8),
            P("AirPods Pro 2", "airpods-pro-2", "apple", "audio", 399, 449, 50, false, "",
                "photo-1600294037681-c80b4cb5b434",
                "Cibdə studiya. USB-C qutu ilə.",
                "Şəffaf rejim, adaptiv səs və Apple cihazları ilə ani keçid.",
                [new("Tip", "Qulaqdaxili ANC"), new("Qutu", "USB-C"), new("Davamlılıq", "IP54"), new("Çip", "H2")], 7),
            P("Apple Watch Ultra 2", "apple-watch-ultra-2", "apple", "geyilen", 1299, null, 14, true, "",
                "photo-1434493789847-2f02dc6ca35d",
                "İdman, səyahət və parlaq gün işığı üçün.",
                "Titan korpus, 3000 nit ekran və dəqiq GPS. Həftəsonu trekləri və həftəiçi bildirişlər eyni saatda.",
                [new("Korpus", "49mm titan"), new("Suya", "100m"), new("GPS", "İki tezlikli"), new("Batareya", "36 saat")], 4),
            P("Galaxy Watch 7", "galaxy-watch-7", "samsung", "geyilen", 499, 579, 20, false, "",
                "photo-1579586337278-3befd40fd17a",
                "Yuxu, nəbz və sakit dizayn.",
                "Gündəlik sağlamlıq izləməsi və AMOLED siferblat. Android ilə təmiz cütləşir.",
                [new("Ekran", "AMOLED"), new("Sensor", "BioActive"), new("Suya", "5ATM"), new("OS", "Wear OS")], 11),
            P("LG OLED evo C5 65\"", "lg-oled-c5-65", "lg", "ekranlar", 3299, 3899, 5, true, "",
                "photo-1593359677879-a4bb92f829d1",
                "Qara həqiqətən qaradır. Kino axşamları üçün.",
                "120Hz, HDMI 2.1 və nazik panel. Film, oyun və matç eyni divarda.",
                [new("Panel", "OLED evo 65\""), new("Tezlik", "120Hz"), new("HDR", "Dolby Vision"), new("HDMI", "4x 2.1")], 2),
            P("Sony Bravia 7 55\"", "sony-bravia-7-55", "sony", "ekranlar", 1899, null, 9, false, "",
                "photo-1461151304267-38535e780c79",
                "Qonaq otağı üçün balanslı Mini LED.",
                "Parlaq gün işığında da təmiz şəkil. Acoustic Surface səsi ayrıca soundbar olmadan da dolur.",
                [new("Panel", "Mini LED 55\""), new("ƏS", "Google TV"), new("HDR", "Dolby Vision"), new("Səs", "Acoustic Surface")], 12),
            P("iPad Pro 13 M4", "ipad-pro-13-m4", "apple", "plansetler", 2199, 2399, 12, true, "",
                "photo-1544244015-0df4b3ffc6b0",
                "Ultra nazik, tandem OLED, qələmlə düşün.",
                "Qeyd, rəsm və yüngül montaj. Magic Keyboard ilə noutbuku əvəz edən günlər olur.",
                [new("Ekran", "13\" Tandem OLED"), new("Çip", "M4"), new("Yaddaş", "256GB"), new("Qələm", "Apple Pencil Pro")], 3),
            P("Canon EOS R8", "canon-eos-r8", "canon", "foto", 2499, null, 7, false, "Yeni",
                "photo-1516035069371-29a1b244cc32",
                "Tam kadr, yüngül gövdə, sürətli fokus.",
                "Səyahət və toy çəkilişi üçün. 4K video və sakit pərdə.",
                [new("Sensor", "24.2MP tam kadr"), new("Video", "4K 60"), new("Stabilizasiya", "Rəqəmsal"), new("Montaj", "RF")], 10),
            P("Logitech MX Master 3S", "mx-master-3s", "logitech", "aksesuarlar", 179, null, 60, false, "",
                "photo-1527864550417-7fd91fc51a46",
                "Səssiz klik, MagSpeed təkər.",
                "Dizayner və developer əli üçün. Üç kompüter arasında bir düymə ilə keçid.",
                [new("Sensor", "8K DPI"), new("Bağlantı", "Bolt / BT"), new("Batareya", "70 gün"), new("Klik", "Səssiz")], 14),
            P("SmartMix Key 75", "smartmix-key-75", "smartmix", "aksesuarlar", 249, 299, 35, true, "",
                "photo-1511467687858-23d96c32e4ae",
                "75% düzüm, isti səs, alüminium gövdə.",
                "Evin öz klaviaturası. Qatı yağ keçidi, PBT düymələr və ağ işıq.",
                [new("Düzüm", "75%"), new("Keçid", "Linear"), new("Korpus", "Alüminium"), new("Bağlantı", "USB-C / BT")], 6),
            P("SmartMix Pulse", "smartmix-pulse", "smartmix", "audio", 329, 399, 28, true, "",
                "photo-1608043152269-423dbba4e7e1",
                "Otağı dolduran simsiz dinamik.",
                "Mətbəx, balkon və kiçik qonaqlıqlar. 16 saat, IPX5 və dərin bass.",
                [new("Güc", "40W"), new("Batareya", "16 saat"), new("Qoruma", "IPX5"), new("Bağlantı", "Bluetooth 5.3")], 5)
        };

        for (var i = 0; i < products.Count; i++)
            products[i].Sku = $"SM-{1001 + i}";
        db.Products.AddRange(products);

        db.Banners.AddRange(
            new Banner
            {
                Title = "Qış işığı.\nYeni ekranlar.",
                Subtitle = "OLED və Mini LED televizorlarda mövsüm qiyməti. Divara qədər çatdırılma Bakı daxilində pulsuzdur.",
                Cta = "Ekranlara bax",
                ImageUrl = "https://images.unsplash.com/photo-1593359677879-a4bb92f829d1?auto=format&fit=crop&w=1600&q=80",
                LinkUrl = "/shop?category=ekranlar",
                SortOrder = 1
            },
            new Banner
            {
                Title = "Səssiz güc.\nM4 nəsli.",
                Subtitle = "MacBook Pro və iPad Pro — montaj, kod və qeyd üçün bir ekosistem.",
                Cta = "Noutbuklar",
                ImageUrl = "https://images.unsplash.com/photo-1517336714731-489689fd1ca8?auto=format&fit=crop&w=1600&q=80",
                LinkUrl = "/shop?category=noutbuklar",
                SortOrder = 2
            },
            new Banner
            {
                Title = "Şəhəri\nsöndür.",
                Subtitle = "ANC qulaqlıqlarda SMART10 kodu ilə əlavə endirim. Çatdırılma haqqı məhsul səhifəsində göstərilir.",
                Cta = "Audioya keç",
                ImageUrl = "https://images.unsplash.com/photo-1546435770-a3e426bf472b?auto=format&fit=crop&w=1600&q=80",
                LinkUrl = "/shop?category=audio&sale=1",
                SortOrder = 3
            });

        db.Announcements.AddRange(
            new Announcement { Message = "Çatdırılma haqqı hər məhsul üçün ayrıca hesablanır", Tone = "info", IsActive = true },
            new Announcement { Message = "SMART10 kodu ilə seçilmiş məhsullarda 10% endirim", Tone = "promo", IsActive = true },
            new Announcement { Message = "Yeni il həftəsi: audio və aksesuarlarda əlavə fürsət", Tone = "promo", IsActive = true });

        db.Coupons.AddRange(
            new Coupon
            {
                Code = "SMART10",
                Description = "Bütün səbətə 10%",
                Type = "percent",
                Value = 10,
                MinOrder = 100,
                UsageLimit = 500,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMonths(4)
            },
            new Coupon
            {
                Code = "MIX50",
                Description = "300 ₼-dən yuxarı sifarişə 50 ₼",
                Type = "fixed",
                Value = 50,
                MinOrder = 300,
                UsageLimit = 200,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMonths(2)
            });

        var admin = new AppUser
        {
            FullName = "SmartMix Admin",
            Email = "admin@smartmix.az",
            PasswordHash = PasswordHasher.Hash("Admin123!"),
            Phone = "+994502223344",
            Role = "Admin"
        };
        var demo = new AppUser
        {
            FullName = "Nigar Əliyeva",
            Email = "demo@smartmix.az",
            PasswordHash = PasswordHasher.Hash("Demo123!"),
            Phone = "+994501112233",
            Role = "Customer",
            CreatedAt = DateTime.UtcNow.AddDays(-20)
        };
        var leyla = new AppUser
        {
            FullName = "Leyla Məmmədova",
            Email = "leyla@smartmix.az",
            PasswordHash = PasswordHasher.Hash("Demo123!"),
            Phone = "+994553334455",
            Role = "Customer",
            CreatedAt = DateTime.UtcNow.AddDays(-40)
        };
        db.Users.AddRange(admin, demo, leyla);
        await db.SaveChangesAsync();

        var bySlug = products.ToDictionary(p => p.Slug);
        db.Reviews.AddRange(
            new Review
            {
                ProductId = bySlug["iphone-16-pro-256"].Id,
                UserId = demo.Id,
                Rating = 5,
                Comment = "Kamera gecə rejimində də təmizdir. Bir həftədir əsas telefonumdur.",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new Review
            {
                ProductId = bySlug["sony-wh-1000xm6"].Id,
                UserId = demo.Id,
                Rating = 5,
                Comment = "Metroda səs-küy demək olar ki, yox olur. Qulaq yastıqları uzun istifadədə də yumşaqdır.",
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new Review
            {
                ProductId = bySlug["macbook-pro-14-m4"].Id,
                UserId = leyla.Id,
                Rating = 4,
                Comment = "Ekran möhtəşəmdir. Qiymət yüksəkdir, amma render zamanı səssiz qalması bunu əsaslandırır.",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new Review
            {
                ProductId = bySlug["lg-oled-c5-65"].Id,
                UserId = leyla.Id,
                Rating = 5,
                Comment = "Qara səviyyəsi kinoya bənzəyir. Divar montajı da səliqəli alındı.",
                CreatedAt = DateTime.UtcNow.AddDays(-4)
            });

        foreach (var group in new[] { "iphone-16-pro-256", "sony-wh-1000xm6", "macbook-pro-14-m4", "lg-oled-c5-65" })
        {
            var product = bySlug[group];
            var related = db.Reviews.Local.Where(r => r.ProductId == product.Id).ToList();
            product.ReviewCount = related.Count;
            product.Rating = related.Count == 0 ? 0 : Math.Round(related.Average(r => r.Rating), 1);
        }

        var hp = bySlug["sony-wh-1000xm6"];
        var ipad = bySlug["ipad-pro-13-m4"];
        db.Orders.AddRange(
            new Order
            {
                Number = "SM-10428",
                UserId = demo.Id,
                Status = OrderStatuses.Processing,
                Subtotal = hp.Price,
                Discount = 0,
                Shipping = 0,
                Total = hp.Price,
                PaymentMethod = "cod",
                PaymentStatus = PaymentStatuses.Cod,
                FullName = demo.FullName,
                Phone = demo.Phone!,
                City = "Bakı",
                Address = "Nəsimi rayonu, 28 May küçəsi 14, m. 8",
                Note = "Axşam 19:00-dan sonra zəng edin",
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                UpdatedAt = DateTime.UtcNow.AddHours(-6),
                Items =
                [
                    new OrderItem
                    {
                        ProductId = hp.Id,
                        ProductName = hp.Name,
                        ImageUrl = hp.ImageUrl,
                        UnitPrice = hp.Price,
                        Quantity = 1
                    }
                ]
            },
            new Order
            {
                Number = "SM-10441",
                UserId = leyla.Id,
                Status = OrderStatuses.Pending,
                Subtotal = ipad.Price,
                Discount = 0,
                Shipping = 0,
                Total = ipad.Price,
                PaymentMethod = "cod",
                PaymentStatus = PaymentStatuses.Cod,
                FullName = leyla.FullName,
                Phone = leyla.Phone!,
                City = "Bakı",
                Address = "Yasamal, Həsən bəy Zərdabi 91",
                CreatedAt = DateTime.UtcNow.AddHours(-5),
                UpdatedAt = DateTime.UtcNow.AddHours(-5),
                Items =
                [
                    new OrderItem
                    {
                        ProductId = ipad.Id,
                        ProductName = ipad.Name,
                        ImageUrl = ipad.ImageUrl,
                        UnitPrice = ipad.Price,
                        Quantity = 1
                    }
                ]
            });

        await db.SaveChangesAsync();
    }

    private static async Task RepairBrokenImagesAsync(AppDbContext db)
    {
        const string broken = "photo-1695048133142-1a20484d2569";
        const string replacement = "https://images.unsplash.com/photo-1726587912121-ea21fcc57ff8?auto=format&fit=crop&w=1400&q=80";

        var products = await db.Products.Where(p => p.ImageUrl.Contains(broken)).ToListAsync();
        foreach (var product in products)
            product.ImageUrl = replacement;

        var items = await db.OrderItems.Where(i => i.ImageUrl.Contains(broken)).ToListAsync();
        foreach (var item in items)
            item.ImageUrl = replacement;

        if (products.Count + items.Count > 0)
            await db.SaveChangesAsync();
    }
}
