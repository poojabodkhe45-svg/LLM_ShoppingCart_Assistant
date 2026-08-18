using CartGenie.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CartGenie.Infrastructure.Persistence;

public static class DbSeeder
{
    /// <summary>
    /// Creates the database schema (if it doesn't exist yet) and seeds the
    /// product catalog if it's empty. Called once at startup from Program.cs.
    ///
    /// This uses EnsureCreated() rather than EF Core migrations. That's a
    /// deliberate choice for this version of the app: it means the database
    /// "just appears" correctly on first run with nothing extra to configure
    /// in Visual Studio (no Package Manager Console step required).
    ///
    /// Trade-off: EnsureCreated() does NOT use the Migrations history table,
    /// so it can't incrementally evolve an existing database's schema later.
    /// If/when you need real schema migrations (e.g. before a production
    /// deploy), switch this to dbContext.Database.MigrateAsync() and run:
    ///   dotnet ef migrations add InitialCreate -p src/CartGenie.Infrastructure -s src/CartGenie.Api
    /// from the solution root once, then redeploy with Migrate() going forward.
    /// </summary>
    public static async Task EnsureCreatedAndSeedAsync(CartGenieDbContext dbContext, ILogger logger)
    {
        logger.LogInformation("Ensuring database exists...");
        await dbContext.Database.EnsureCreatedAsync();

        if (!await dbContext.Products.AnyAsync())
        {
            logger.LogInformation("Seeding product catalog...");
            var products = ProductSeedData.GetProducts();
            dbContext.Products.AddRange(products);
            await dbContext.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} products.", products.Count);
        }

        // Seed default InventorySyncConfig
        if (!await dbContext.InventorySyncConfigs.AnyAsync())
        {
            logger.LogInformation("Seeding default dynamic SQL configuration...");
            dbContext.InventorySyncConfigs.Add(new CartGenie.Domain.Entities.InventorySyncConfig
            {
                ConnectionString = "Server=(localdb)\\mssqllocaldb;Database=CartGenieDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True",
                TableName = "ExternalProducts",
                IsSyncEnabled = true,
                ColExternalId = "ExtId",
                ColName = "ExtName",
                ColDescription = "ExtDescription",
                ColCategory = "ExtCategory",
                ColBrand = "ExtBrand",
                ColPrice = "ExtPrice",
                ColStockQuantity = "ExtStockQuantity",
                ColImageUrl = "ExtImageUrl",
                ColFeatures = "ExtFeatures",
                ColRating = "ExtRating",
                ColReviewCount = "ExtReviewCount"
            });
            await dbContext.SaveChangesAsync();
        }

        // Seed the ExternalProducts demo table
        logger.LogInformation("Ensuring demo ExternalProducts table exists...");
        await dbContext.Database.ExecuteSqlRawAsync(@"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ExternalProducts')
            BEGIN
                CREATE TABLE ExternalProducts (
                    ExtId INT IDENTITY(1,1) PRIMARY KEY,
                    ExtName NVARCHAR(200) NOT NULL,
                    ExtDescription NVARCHAR(2000) NOT NULL,
                    ExtCategory NVARCHAR(100) NOT NULL,
                    ExtBrand NVARCHAR(100) NOT NULL,
                    ExtPrice DECIMAL(18,2) NOT NULL,
                    ExtStockQuantity INT NOT NULL,
                    ExtImageUrl NVARCHAR(500) NOT NULL,
                    ExtFeatures NVARCHAR(1000) NOT NULL,
                    ExtRating FLOAT NOT NULL,
                    ExtReviewCount INT NOT NULL
                );
                
                -- Insert external products
                INSERT INTO ExternalProducts (ExtName, ExtDescription, ExtCategory, ExtBrand, ExtPrice, ExtStockQuantity, ExtImageUrl, ExtFeatures, ExtRating, ExtReviewCount)
                VALUES 
                ('Ergonomic Memory Foam Footrest', 'Teardrop design foot rest for office desk support and comfort.', 'Office Accessories', 'ErgoComfort', 29.99, 150, '/images/products/placeholder.svg', 'Memory Foam|Non-slip Bottom|Washable Cover', 4.5, 98),
                ('Dual Monitor Stand Mount', 'Heavy duty gas spring desk mount for two screens up to 27 inches.', 'Office Equipment', 'MountIt', 69.99, 80, '/images/products/placeholder.svg', 'Gas Spring|360 Degree Rotation|Cable Management', 4.7, 142),
                ('LED Desk Lamp with Wireless Charger', 'Eye-caring table lamp with USB charging port and fast wireless charger.', 'Office Equipment', 'Lumina', 39.99, 120, '/images/products/placeholder.svg', 'Wireless Charging|5 Color Modes|Dimmer Touch Control', 4.6, 210),
                ('Active Noise Cancelling Bluetooth Headset', 'Wireless over-ear headphones with premium sound quality and microphone.', 'Audio', 'SoundWave', 129.99, 50, '/images/products/placeholder.svg', 'ANC|40hr Battery|Hi-Res Audio', 4.8, 315),
                ('Custom Mechanical Keyboard (Linear Switches)', 'Hot-swappable 75% layout mechanical gaming keyboard with RGB backlight.', 'Computer Accessories', 'KeyCraze', 89.99, 65, '/images/products/placeholder.svg', 'Linear Red Switches|Hot-Swappable|RGB Backlight', 4.4, 73),
                ('Vertical Ergonomic Wireless Mouse', 'Rechargeable vertical mouse designed to reduce wrist strain and fatigue.', 'Computer Accessories', 'ErgoComfort', 34.99, 90, '/images/products/placeholder.svg', 'Ergonomic Vertical Design|Wireless 2.4G|Adjustable DPI', 4.3, 88),
                ('Extra Large Felt Desk Mat', 'Soft wool-blend felt desk blotter pad for keyboard and mouse.', 'Office Accessories', 'DeskDecor', 19.99, 200, '/images/products/placeholder.svg', 'Felt Wool Material|Non-slip Backing|Large Size 35x17', 4.2, 54),
                ('Triple Display USB-C Docking Station', 'Multiport adapter hub with dual HDMI, DisplayPort, Ethernet, and Power Delivery.', 'Networking & Connectivity', 'LinkFast', 149.99, 40, '/images/products/placeholder.svg', 'Triple Display|100W PD|10 Ports in 1', 4.7, 105),
                ('Smart Coffee Mug Warmer with Gravity Sensor', 'Electric mug heater with auto shut-off for desk office use.', 'Office Accessories', 'SmartHome', 24.99, 110, '/images/products/placeholder.svg', 'Gravity-Induction Sensor|3 Temp Settings|Waterproof Design', 4.1, 47),
                ('Ergonomic Memory Foam Seat Cushion', 'Orthopedic seat cushion for office chair tailbone pain relief.', 'Office Accessories', 'ErgoComfort', 35.99, 130, '/images/products/placeholder.svg', 'Memory Foam|Coccyx Relief|Non-slip Base', 4.5, 120);
            END
        ");
    }
}
