using EcommerceApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EcommerceApi.Infrastructure.Data;

public class DbInitializer
{
    private readonly AppDbContext _context;
    private readonly ILogger<DbInitializer> _logger;

    public DbInitializer(AppDbContext context, ILogger<DbInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        try
        {
            // Seed Admin User if not exists
            var adminUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "admin@ecommerce.com");
            if (adminUser == null)
            {
                await CreateAdminUser();
            }

            // Seed Categories if empty
            if (!await _context.Categories.AnyAsync())
            {
                await SeedCategories();
            }

            // Seed Products if empty
            if (!await _context.Products.AnyAsync())
            {
                await SeedProducts();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    private async Task CreateAdminUser()
    {
        var admin = new User
        {
            Email = "admin@ecommerce.com",
            FirstName = "System",
            LastName = "Admin",
            DisplayName = "System Admin",
            EmailVerified = true,
            Role = "Admin", // Explicitly set role
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _context.Users.AddAsync(admin);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Default Admin user created successfully.");
    }

    private async Task SeedCategories()
    {
        var categories = new List<Category>
        {
            new() { Name = "Electronics", Slug = "electronics", Description = "Latest gadgets and electronic devices", ImageUrl = "https://images.unsplash.com/photo-1498049794561-7780e7231661?auto=format&fit=crop&w=640&q=80" },
            new() { Name = "Fashion", Slug = "fashion", Description = "Trendy clothing and accessories", ImageUrl = "https://images.unsplash.com/photo-1445205170230-053b83016050?auto=format&fit=crop&w=640&q=80" },
            new() { Name = "Home & Living", Slug = "home-living", Description = "Furniture and home decor", ImageUrl = "https://images.unsplash.com/photo-1484101403633-562f891dc89a?auto=format&fit=crop&w=640&q=80" },
            new() { Name = "Sports & Fitness", Slug = "sports-fitness", Description = "Sports equipment and activewear", ImageUrl = "https://images.unsplash.com/photo-1517836357463-d25dfeac3438?auto=format&fit=crop&w=640&q=80" },
            new() { Name = "Beauty & Care", Slug = "beauty-care", Description = "Beauty products and skincare", ImageUrl = "https://images.unsplash.com/photo-1596462502278-27bfdd403348?auto=format&fit=crop&w=640&q=80" },
            new() { Name = "Accessories", Slug = "accessories", Description = "Watches, bags, and jewelry", ImageUrl = "https://images.unsplash.com/photo-1523275335684-37898b6baf30?auto=format&fit=crop&w=640&q=80" }
        };

        await _context.Categories.AddRangeAsync(categories);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Seeded 6 Categories.");
    }

    private async Task SeedProducts()
    {
        var categories = await _context.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);
        if (!categories.Any()) return;

        var products = new List<Product>();
        var now = DateTime.UtcNow;

        // ========== FLASH SALE PRODUCTS (10) ==========
        var flashSaleProducts = new[]
        {
            ("Wireless Bluetooth Headphones", "electronics", 299.99m, 35, new[] {
                "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1583394838336-acd977736f90?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1484704849700-f032a568e944?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1546435770-a3e426bf472b?auto=format&fit=crop&w=640&q=80"
            }),
            ("Premium Leather Jacket", "fashion", 450.00m, 40, new[] {
                "https://images.unsplash.com/photo-1551028719-00167b16eac5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1591047139829-d91aecb6caea?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1548126032-079a0fb0099d?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=640&q=80"
            }),
            ("Modern Floor Lamp", "home-living", 189.99m, 25, new[] {
                "https://images.unsplash.com/photo-1507473885765-e6ed057f782c?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1513506003901-1e6a229e2d15?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1540932239986-30128078f3c5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1494438639946-1ebd1d20bf85?auto=format&fit=crop&w=640&q=80"
            }),
            ("Professional Yoga Mat", "sports-fitness", 79.99m, 30, new[] {
                "https://images.unsplash.com/photo-1601925260368-ae2f83cf8b7f?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1544367567-0f2fcb009e0b?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1506126613408-eca07ce68773?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1599058917212-d750089bc07e?auto=format&fit=crop&w=640&q=80"
            }),
            ("Luxury Skincare Set", "beauty-care", 199.99m, 45, new[] {
                "https://images.unsplash.com/photo-1596462502278-27bfdd403348?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1570194065650-d99fb4b38b15?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1556228578-0d85b1a4d571?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1598440947619-2c35fc9aa908?auto=format&fit=crop&w=640&q=80"
            }),
            ("Classic Leather Watch", "accessories", 349.99m, 20, new[] {
                "https://images.unsplash.com/photo-1523275335684-37898b6baf30?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1546868871-7041f2a55e12?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1524592094714-0f0654e20314?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1533139502658-0198f920d8e8?auto=format&fit=crop&w=640&q=80"
            }),
            ("Smart Fitness Tracker", "electronics", 149.99m, 50, new[] {
                "https://images.unsplash.com/photo-1575311373937-040b8e1fd5b6?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1557438159-51eec7a6c9e8?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1508685096489-7aacd43bd3b1?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1510017803434-a899398421b3?auto=format&fit=crop&w=640&q=80"
            }),
            ("Designer Sunglasses", "accessories", 220.00m, 35, new[] {
                "https://images.unsplash.com/photo-1511499767150-a48a237f0083?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1473496169904-658ba7c44d8a?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1508296695146-257a814070b4?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1577803645773-f96470509666?auto=format&fit=crop&w=640&q=80"
            }),
            ("Velvet Accent Chair", "home-living", 399.99m, 25, new[] {
                "https://images.unsplash.com/photo-1555041469-a586c61ea9bc?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1506439773649-6e0eb8cfb237?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1567538096630-e0c55bd6374c?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1598300042247-d088f8ab3a91?auto=format&fit=crop&w=640&q=80"
            }),
            ("Running Shoes Pro", "sports-fitness", 179.99m, 40, new[] {
                "https://images.unsplash.com/photo-1542291026-7eec264c27ff?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1595950653106-6c9ebd614d3a?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1606107557195-0e29a4b5b4aa?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1551107696-a4b0c5a0d9a2?auto=format&fit=crop&w=640&q=80"
            })
        };

        foreach (var (name, categorySlug, price, discount, images) in flashSaleProducts)
        {
            products.Add(CreateProduct(name, categorySlug, price, categories, images, isFlashSale: true, discount: discount));
        }

        // ========== BEST SELLING PRODUCTS (10) ==========
        var bestSellingProducts = new[]
        {
            ("MacBook Pro 16\"", "electronics", 2499.99m, new[] {
                "https://images.unsplash.com/photo-1517336714731-489689fd1ca8?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1541807084-5c52b6b92e00?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1611186871348-b1ce696e52c9?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?auto=format&fit=crop&w=640&q=80"
            }),
            ("Classic Denim Jeans", "fashion", 89.99m, new[] {
                "https://images.unsplash.com/photo-1542272604-787c3835535d?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1541099649105-f69ad21f3246?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1604176354204-9268737828e4?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1582552938357-32b906df40cb?auto=format&fit=crop&w=640&q=80"
            }),
            ("Scandinavian Sofa", "home-living", 1299.99m, new[] {
                "https://images.unsplash.com/photo-1555041469-a586c61ea9bc?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1493663284031-b7e3aefcae8e?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1550254478-ead40cc54513?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1567016432779-094069958ea5?auto=format&fit=crop&w=640&q=80"
            }),
            ("Adjustable Dumbbells Set", "sports-fitness", 299.99m, new[] {
                "https://images.unsplash.com/photo-1584735935682-2f2b69dff9d2?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1583454110551-21f2fa2afe61?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1526506118085-60ce8714f8c5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?auto=format&fit=crop&w=640&q=80"
            }),
            ("Premium Face Serum", "beauty-care", 85.00m, new[] {
                "https://images.unsplash.com/photo-1620916566398-39f1143ab7be?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1608248597279-f99d160bfbc8?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1571781535093-27928d327882?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1556228578-0d85b1a4d571?auto=format&fit=crop&w=640&q=80"
            }),
            ("Minimalist Backpack", "accessories", 129.99m, new[] {
                "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1581605405669-fcdf81165afa?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1622560480605-d83c853bc5c3?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1491637639811-60e2756cc1c7?auto=format&fit=crop&w=640&q=80"
            }),
            ("Noise Cancelling Earbuds", "electronics", 199.99m, new[] {
                "https://images.unsplash.com/photo-1590658268037-6bf12165a8df?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1606220588913-b3aacb4d2f46?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1598331668826-20cecc596b86?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1631867675167-90a456a90863?auto=format&fit=crop&w=640&q=80"
            }),
            ("Cotton Hoodie", "fashion", 69.99m, new[] {
                "https://images.unsplash.com/photo-1556821840-3a63f95609a7?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1578768079052-aa76e52ff62e?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1509942774463-acf339cf87d5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1614975059251-992f11792b9f?auto=format&fit=crop&w=640&q=80"
            }),
            ("Ceramic Vase Set", "home-living", 79.99m, new[] {
                "https://images.unsplash.com/photo-1578500494198-246f612d3b3d?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1581783342308-f792dbdd27c5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1612196808214-b8e1d6145a8c?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1602028915047-37269d1a73f7?auto=format&fit=crop&w=640&q=80"
            }),
            ("Resistance Bands Kit", "sports-fitness", 39.99m, new[] {
                "https://images.unsplash.com/photo-1598289431512-b97b0917affc?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1517130038641-a774d04afb3c?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1571019614242-c5c5dee9f50b?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1599058917765-a780eda07a3e?auto=format&fit=crop&w=640&q=80"
            })
        };

        var random = new Random(42); // Fixed seed for consistent results
        foreach (var (name, categorySlug, price, images) in bestSellingProducts)
        {
            products.Add(CreateProduct(name, categorySlug, price, categories, images, isBestSelling: true, salesCount: random.Next(800, 2000)));
        }

        // ========== NEW ARRIVALS (10) ==========
        var newArrivalProducts = new[]
        {
            ("iPhone 15 Pro Max", "electronics", 1199.99m, new[] {
                "https://images.unsplash.com/photo-1695048133142-1a20484d2569?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1592750475338-74b7b21085ab?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1565849904461-04a58ad377e0?auto=format&fit=crop&w=640&q=80"
            }),
            ("Silk Blouse", "fashion", 159.99m, new[] {
                "https://images.unsplash.com/photo-1604695573706-53170668f6a6?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1485462537746-965f33f7f6a7?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1562572159-4efc207f5aff?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1596755094514-f87e34085b2c?auto=format&fit=crop&w=640&q=80"
            }),
            ("Marble Coffee Table", "home-living", 549.99m, new[] {
                "https://images.unsplash.com/photo-1533090481720-856c6e3c1fdc?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1532372320572-cda25653a26d?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1611486212557-88be5ff6f941?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1618220179428-22790b461013?auto=format&fit=crop&w=640&q=80"
            }),
            ("Smart Jump Rope", "sports-fitness", 49.99m, new[] {
                "https://images.unsplash.com/photo-1434682881908-b43d0467b798?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1517344884509-a0c97ec11bcc?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1599058945522-28d584b6f0ff?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?auto=format&fit=crop&w=640&q=80"
            }),
            ("Vitamin C Brightening Cream", "beauty-care", 65.00m, new[] {
                "https://images.unsplash.com/photo-1556228841-a3c527ebefe5?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1619451334792-150fd785ee74?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1611930022073-b7a4ba5fcccd?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1601049541289-9b1b7bbbfe19?auto=format&fit=crop&w=640&q=80"
            }),
            ("Gold Chain Necklace", "accessories", 299.99m, new[] {
                "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1611591437281-460bfbe1220a?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1602751584552-8ba73aad10e1?auto=format&fit=crop&w=640&q=80"
            }),
            ("4K Webcam Pro", "electronics", 179.99m, new[] {
                "https://images.unsplash.com/photo-1587826080692-f439cd0b70da?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1596566267583-d28b0c7ce08e?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1611532736597-de2d4265fba3?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1593642632559-0c6d3fc62b89?auto=format&fit=crop&w=640&q=80"
            }),
            ("Linen Summer Dress", "fashion", 119.99m, new[] {
                "https://images.unsplash.com/photo-1572804013427-4d7ca7268217?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1595777457583-95e059d581b8?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1515372039744-b8f02a3ae446?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1585487000160-6ebcfceb0d03?auto=format&fit=crop&w=640&q=80"
            }),
            ("Aromatherapy Diffuser", "home-living", 59.99m, new[] {
                "https://images.unsplash.com/photo-1602928321679-560bb453f190?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1608571423902-eed4a5ad8108?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1547887538-047f814bfb64?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1600857062241-98e5dba7f214?auto=format&fit=crop&w=640&q=80"
            }),
            ("Leather Wallet", "accessories", 89.99m, new[] {
                "https://images.unsplash.com/photo-1627123424574-724758594e93?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1606503825008-909a67e63c3d?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1624996379671-b4d0837e45cb?auto=format&fit=crop&w=640&q=80",
                "https://images.unsplash.com/photo-1559563458-527698bf5295?auto=format&fit=crop&w=640&q=80"
            })
        };

        foreach (var (name, categorySlug, price, images) in newArrivalProducts)
        {
            products.Add(CreateProduct(name, categorySlug, price, categories, images, isNew: true, createdAt: now.AddDays(-random.Next(1, 7))));
        }

        await _context.Products.AddRangeAsync(products);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Seeded 30 Products (10 Flash Sales, 10 Best Sellers, 10 New Arrivals).");
    }

    private Product CreateProduct(
        string name,
        string categorySlug,
        decimal price,
        Dictionary<string, int> categories,
        string[] images,
        bool isFlashSale = false,
        bool isBestSelling = false,
        bool isNew = false,
        int discount = 0,
        int salesCount = 0,
        DateTime? createdAt = null)
    {
        var now = DateTime.UtcNow;
        var random = new Random();

        return new Product
        {
            Name = name,
            Description = $"Premium quality {name.ToLower()}. Crafted with attention to detail and designed for everyday excellence. Experience the perfect blend of style, comfort, and durability.",
            Price = price,
            Rating = random.Next(4, 6),
            ReviewCount = random.Next(50, 500),
            InStock = true,
            AvailableQuantity = random.Next(20, 100),
            Discount = discount,
            ImageUrl = images[0],
            CategoryId = categories.GetValueOrDefault(categorySlug, 1),
            IsNew = isNew,
            IsBestSelling = isBestSelling,
            IsFlashSale = isFlashSale,
            SalesCount = salesCount > 0 ? salesCount : random.Next(10, 200),
            CreatedAt = createdAt ?? now.AddDays(-random.Next(30, 365)),
            UpdatedAt = now,
            Images = images.Select((url, index) => new ProductImage
            {
                ImageUrl = url,
                DisplayOrder = index + 1,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList()
        };
    }
}
