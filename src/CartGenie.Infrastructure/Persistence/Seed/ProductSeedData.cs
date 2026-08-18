using CartGenie.Domain.Entities;

namespace CartGenie.Infrastructure.Persistence.Seed;

/// <summary>
/// Static seed catalog. Each product has a description and feature list rich
/// enough that both the offline keyword-hashing embeddings and a real OpenAI
/// embedding model can retrieve sensible matches for the example prompts
/// listed in the spec (conference room setup, gaming setup, home office, etc.).
/// </summary>
public static class ProductSeedData
{
    public static List<Product> GetProducts()
    {
        var products = new List<(string Name, string Description, string Category, string Brand, decimal Price, string Features, double Rating, int Reviews)>
        {
            // Office Furniture
            ("Conference Table 10-Seat", "Large rectangular conference table seating up to 10 people, ideal for meeting rooms and boardrooms.", "Office Furniture", "Steelcase", 1899.00m, "Solid wood veneer|Cable management|Seats 10|Scratch resistant", 4.6, 212),
            ("Conference Table 6-Seat", "Compact conference table for smaller meeting rooms, seats up to 6 people comfortably.", "Office Furniture", "Steelcase", 999.00m, "Seats 6|Cable management|Laminate finish", 4.4, 158),
            ("Ergonomic Office Chair", "Adjustable ergonomic office chair with lumbar support, ideal for long workdays and meeting rooms alike.", "Office Furniture", "Herman Miller", 349.00m, "Lumbar support|Adjustable height|Breathable mesh|360 swivel", 4.7, 980),
            ("Executive Leather Chair", "Premium leather executive chair for offices and conference rooms, padded armrests and headrest.", "Office Furniture", "La-Z-Boy", 459.00m, "Genuine leather|Padded headrest|Tilt lock|Premium finish", 4.5, 340),
            ("Budget Stacking Chair", "Affordable stackable chair for classrooms, seminar rooms, and overflow seating.", "Office Furniture", "HON", 89.00m, "Stackable|Lightweight|Easy to clean", 4.1, 410),
            ("Standing Desk Electric", "Height-adjustable electric standing desk with memory presets, great for a home office or startup workspace.", "Office Furniture", "Uplift", 599.00m, "Electric height adjust|Memory presets|Cable tray|Sturdy steel frame", 4.6, 540),
            ("Compact Office Desk", "Space-saving desk suited for home offices and small workstations.", "Office Furniture", "IKEA", 199.00m, "Compact footprint|Cable grommet|Easy assembly", 4.2, 670),
            ("Reception Desk L-Shape", "Modern L-shaped reception desk for lobbies and front-of-office areas, includes raised counter.", "Office Furniture", "Bush Business", 1299.00m, "L-shaped|Raised counter|Cable management|Modern laminate", 4.4, 95),
            ("Reception Waiting Bench", "3-seat upholstered waiting bench for reception areas and lobbies.", "Office Furniture", "HON", 449.00m, "3-seat|Upholstered|Steel frame", 4.3, 120),
            ("Bookshelf 5-Tier", "Open 5-tier bookshelf for offices, classrooms, and home workspaces.", "Office Furniture", "IKEA", 129.00m, "5 tiers|Open shelving|Easy assembly", 4.3, 300),
            ("Filing Cabinet 3-Drawer", "Lockable 3-drawer filing cabinet for office document storage.", "Office Furniture", "HON", 219.00m, "Lockable|3 drawers|Steel construction", 4.2, 188),
            ("Whiteboard 6ft Magnetic", "Large 6-foot magnetic whiteboard for conference rooms and classrooms, includes marker tray.", "Office Furniture", "Quartet", 179.00m, "Magnetic surface|6ft wide|Includes marker tray|Wall mountable", 4.5, 260),
            ("Mobile Whiteboard Easel", "Rolling whiteboard easel, double-sided, suited for seminar rooms and classrooms.", "Office Furniture", "Quartet", 149.00m, "Double sided|Rolling casters|Height adjustable", 4.3, 142),

            // Conference Equipment
            ("4K Conference Camera", "Wide-angle 4K PTZ camera designed for video conferencing in meeting rooms.", "Conference Equipment", "Logitech", 399.00m, "4K resolution|Auto-framing|Wide 90-degree FOV|USB-C", 4.7, 510),
            ("Conference Speakerphone", "360-degree omnidirectional speakerphone for clear audio conferencing in meeting rooms.", "Conference Equipment", "Jabra", 249.00m, "360 audio pickup|Echo cancellation|Bluetooth + USB", 4.6, 380),
            ("Wireless Presentation System", "Wireless screen-sharing device that lets meeting participants present from laptops without cables.", "Conference Equipment", "Barco", 699.00m, "Wireless screen share|Multi-device|One-click connect", 4.5, 165),
            ("All-in-One Video Bar", "Compact all-in-one video conferencing bar with camera, mic array, and speakers built in.", "Conference Equipment", "Poly", 899.00m, "Integrated camera+mic+speaker|Auto framing|Plug and play", 4.6, 220),
            ("HDMI Cable 10ft", "High-speed 10ft HDMI cable supporting 4K@60Hz, ideal for connecting displays and conferencing gear.", "Cables", "AmazonBasics", 12.99m, "4K@60Hz|10ft length|Gold-plated connectors", 4.4, 1500),
            ("HDMI Cable 25ft", "Long-run 25ft HDMI cable for connecting displays across larger conference or presentation rooms.", "Cables", "AmazonBasics", 22.99m, "4K@60Hz|25ft length|Durable braided shell", 4.3, 640),
            ("USB-C to HDMI Adapter", "Compact USB-C to HDMI adapter for connecting modern laptops to displays and projectors.", "Cables", "Anker", 19.99m, "USB-C input|4K@30Hz output|Plug and play", 4.5, 980),
            ("Wireless Router AX3000", "Dual-band Wi-Fi 6 router suitable for offices, conference rooms, and home networking.", "Networking", "TP-Link", 129.00m, "Wi-Fi 6|Dual-band|AX3000 speed|4 LAN ports", 4.6, 1340),
            ("Mesh Wi-Fi System 3-Pack", "Whole-office mesh Wi-Fi system for consistent coverage across larger spaces.", "Networking", "Eero", 279.00m, "Mesh coverage|3-pack|Easy app setup", 4.5, 890),
            ("8-Port Gigabit Switch", "Unmanaged 8-port gigabit ethernet switch for expanding wired office networking.", "Networking", "Netgear", 39.99m, "8 ports|Gigabit speed|Plug and play", 4.4, 720),
            ("PoE Network Switch 16-Port", "16-port Power-over-Ethernet switch, useful for powering IP cameras and access points in a conference setup.", "Networking", "TP-Link", 159.00m, "16 ports|PoE+ powered|Rack mountable", 4.3, 210),

            // Electronics / TVs / Monitors
            ("65-inch 4K Smart TV", "Large 65-inch 4K smart display ideal for presentations and conference room screen sharing.", "Electronics", "Samsung", 799.00m, "65-inch|4K UHD|Smart TV apps|HDMI x4", 4.6, 1200),
            ("55-inch 4K Smart TV", "55-inch 4K smart display, good fit for smaller meeting rooms and reception areas.", "Electronics", "LG", 599.00m, "55-inch|4K UHD|webOS smart platform", 4.5, 980),
            ("Short-Throw Projector", "Compact short-throw projector for presentations, classrooms, and seminar rooms.", "Conference Equipment", "Epson", 649.00m, "Short throw|1080p|3LCD bright image|Built-in speaker", 4.5, 340),
            ("4K Home Theater Projector", "High-brightness 4K projector suited for larger rooms, home theaters, and presentation spaces.", "Electronics", "BenQ", 1199.00m, "4K resolution|High brightness|HDR support", 4.6, 410),
            ("27-inch 4K Monitor", "27-inch 4K IPS monitor offering sharp detail for design work and productivity.", "Monitors", "Dell", 379.00m, "27-inch|4K UHD IPS|USB-C|Height adjustable stand", 4.7, 860),
            ("34-inch Curved Ultrawide Monitor", "34-inch curved ultrawide monitor great for productivity multitasking and immersive gaming.", "Monitors", "LG", 499.00m, "34-inch curved|Ultrawide 21:9|144Hz", 4.6, 540),
            ("27-inch 240Hz Gaming Monitor", "Fast 240Hz gaming monitor with low input lag, built for competitive esports play.", "Gaming", "ASUS", 449.00m, "240Hz refresh|1ms response|G-Sync compatible", 4.7, 720),
            ("32-inch 4K Gaming Monitor", "32-inch 4K HDR gaming monitor combining sharp visuals with smooth 144Hz gameplay.", "Gaming", "Samsung", 699.00m, "32-inch 4K|144Hz|HDR10|G-Sync compatible", 4.6, 380),
            ("Dual Monitor Desk Mount", "Adjustable dual-monitor desk mount arm, frees up desk space for home office and gaming setups.", "Office Accessories", "Ergotron", 149.00m, "Dual monitor|Gas-spring arm|Easy tilt and swivel", 4.5, 460),

            // Gaming
            ("Gaming PC RTX 4070", "High-performance gaming desktop with RTX 4070 graphics, built for demanding modern titles.", "Gaming", "CyberPowerPC", 1899.00m, "RTX 4070|32GB RAM|1TB NVMe SSD|RGB lighting", 4.6, 290),
            ("Budget Gaming PC RTX 4060", "Entry-level gaming desktop with RTX 4060, solid 1080p/1440p performance at a lower price.", "Gaming", "CyberPowerPC", 1199.00m, "RTX 4060|16GB RAM|512GB NVMe SSD", 4.4, 410),
            ("Mechanical Gaming Keyboard", "RGB mechanical keyboard with tactile switches, popular upgrade for gaming setups.", "Gaming", "Razer", 129.00m, "Mechanical switches|RGB backlight|Programmable keys", 4.7, 1100),
            ("Wireless Gaming Mouse", "Lightweight wireless gaming mouse with high-precision sensor and long battery life.", "Gaming", "Logitech", 79.00m, "Wireless|25K DPI sensor|70hr battery", 4.6, 1340),
            ("Gaming Headset 7.1 Surround", "Comfortable gaming headset with 7.1 surround sound and noise-cancelling mic.", "Gaming", "SteelSeries", 99.00m, "7.1 surround|Noise-cancelling mic|Memory foam cushions", 4.5, 980),
            ("RGB Gaming Chair", "Ergonomic gaming chair with adjustable lumbar support, reclines for marathon sessions.", "Gaming", "Secretlab", 449.00m, "Ergonomic design|Adjustable lumbar|Reclines 165 degrees", 4.6, 620),
            ("Streaming Webcam 1080p", "Crisp 1080p webcam designed for streaming and video calls with auto-focus.", "Gaming", "Logitech", 89.00m, "1080p 60fps|Auto-focus|Wide FOV", 4.5, 760),
            ("Streaming Capture Card", "USB capture card for streaming and recording console or PC gameplay in high quality.", "Gaming", "Elgato", 179.00m, "4K60 passthrough|Low latency|Plug and play", 4.6, 340),
            ("Ring Light for Streaming", "10-inch ring light with adjustable brightness, ideal for streaming and podcast video setups.", "Gaming", "Neewer", 39.99m, "10-inch ring|Adjustable brightness|Phone clamp included", 4.4, 510),
            ("Stream Deck Controller", "Customizable button controller for streamers to trigger scenes, sounds, and macros instantly.", "Gaming", "Elgato", 149.00m, "15 customizable keys|LCD icons|Plugin ecosystem", 4.6, 430),
            ("Gaming Desk RGB", "Spacious gaming desk with built-in RGB lighting and cable management grommets.", "Gaming", "Eureka Ergonomic", 249.00m, "RGB lighting|Cable management|Large surface", 4.4, 290),

            // Laptops
            ("Business Ultrabook 14-inch", "Lightweight 14-inch business laptop with all-day battery life, suited for office and startup teams.", "Laptops", "Dell", 1099.00m, "14-inch FHD|16GB RAM|512GB SSD|All-day battery", 4.6, 540),
            ("Developer Laptop 16-inch", "Powerful 16-inch laptop with high-performance CPU, suited for development and creative work.", "Laptops", "Apple", 1999.00m, "16-inch display|32GB RAM|1TB SSD|All-day battery", 4.8, 720),
            ("Budget Office Laptop", "Affordable laptop for everyday office tasks, browsing, and video calls.", "Laptops", "Acer", 449.00m, "15.6-inch FHD|8GB RAM|256GB SSD", 4.2, 980),
            ("Gaming Laptop RTX 4060", "Portable gaming laptop with RTX 4060 graphics and a high refresh rate display.", "Gaming", "ASUS ROG", 1399.00m, "RTX 4060|165Hz display|16GB RAM|1TB SSD", 4.5, 460),
            ("2-in-1 Convertible Laptop", "Versatile 2-in-1 touchscreen laptop, folds into tablet mode for presentations.", "Laptops", "Lenovo", 899.00m, "Touchscreen|360-degree hinge|13-inch|16GB RAM", 4.4, 310),

            // Home Office / Lighting / Audio / Storage
            ("LED Desk Lamp Adjustable", "Adjustable LED desk lamp with multiple brightness levels, ideal for home office workspaces.", "Lighting", "BenQ", 89.00m, "Adjustable brightness|Eye-care LED|USB charging port", 4.6, 690),
            ("Smart LED Bulb Pack 4", "4-pack of smart LED bulbs controllable via app, supports dimming and scheduling.", "Lighting", "Philips Hue", 99.00m, "App controlled|Dimmable|4-pack|Energy efficient", 4.7, 1450),
            ("Desk Pad Large", "Large PU leather desk pad protecting surfaces while providing a smooth mousing area.", "Office Accessories", "Anker", 24.99m, "Large size|Water resistant|Non-slip base", 4.5, 870),
            ("Noise-Cancelling Headphones", "Over-ear noise-cancelling headphones suited for focus work and calls in open offices.", "Audio", "Sony", 349.00m, "Active noise cancelling|30hr battery|Multipoint Bluetooth", 4.7, 1320),
            ("Conference Room Soundbar", "Compact soundbar designed to improve audio clarity in meeting rooms and presentation spaces.", "Audio", "Bose", 299.00m, "Clear voice audio|Bluetooth|Compact design", 4.5, 240),
            ("USB Condenser Microphone", "Plug-and-play USB condenser microphone, popular for podcasting and streaming setups.", "Audio", "Blue", 99.00m, "USB plug and play|Cardioid pickup|Studio quality", 4.7, 1080),
            ("Podcast Mixer 4-Channel", "4-channel audio mixer for podcast and recording studio setups, supports multiple microphones.", "Audio", "Rode", 249.00m, "4-channel|XLR + USB|Built-in effects", 4.6, 210),
            ("Boom Arm Mic Stand", "Adjustable boom arm microphone stand for podcast and streaming desk setups.", "Audio", "Rode", 59.00m, "Adjustable arm|Desk clamp mount|Cable management", 4.5, 480),
            ("External SSD 1TB", "Fast portable 1TB external SSD for backups and media storage.", "Storage", "SanDisk", 89.00m, "1TB capacity|USB-C|Compact and durable", 4.6, 920),
            ("NAS Storage 4-Bay", "4-bay network-attached storage device for shared office file storage and backups.", "Storage", "Synology", 599.00m, "4-bay|RAID support|Gigabit ethernet", 4.6, 310),
            ("Wireless Charging Pad", "Fast wireless charging pad for desks, compatible with most modern phones.", "Office Accessories", "Anker", 29.99m, "15W fast charging|Compact|Non-slip surface", 4.4, 640),
            ("USB-C Docking Station", "Docking station expanding a single USB-C laptop port into multiple display, USB, and ethernet ports.", "Office Accessories", "CalDigit", 199.00m, "Dual 4K display support|10 ports|Single cable to laptop", 4.6, 390),
            ("Webcam Ring Light Combo", "Combo pack pairing a 1080p webcam with a ring light, suited for video calls and content creation.", "Office Accessories", "Logitech", 119.00m, "1080p webcam|Ring light included|Easy desk mount", 4.4, 260),

            // Kitchen Appliances (small office break-room set)
            ("Office Coffee Maker 12-Cup", "12-cup drip coffee maker suited for office break rooms.", "Kitchen Appliances", "Cuisinart", 79.00m, "12-cup capacity|Programmable timer|Auto shutoff", 4.5, 540),
            ("Mini Fridge Office", "Compact mini fridge for office break rooms and small kitchen areas.", "Kitchen Appliances", "Frigidaire", 159.00m, "3.2 cu ft|Reversible door|Quiet operation", 4.4, 410),
            ("Microwave Countertop 0.9 cu ft", "Compact countertop microwave suitable for office break rooms.", "Kitchen Appliances", "Toshiba", 89.00m, "0.9 cu ft|10 power levels|Easy-clean interior", 4.3, 670),
            ("Electric Kettle 1.7L", "Fast-boil electric kettle for office kitchens and break areas.", "Kitchen Appliances", "Hamilton Beach", 34.99m, "1.7L capacity|Auto shutoff|Boil-dry protection", 4.5, 530),
            ("Water Cooler Dispenser", "Bottom-loading water cooler dispenser with hot and cold settings for office spaces.", "Kitchen Appliances", "Avalon", 219.00m, "Hot and cold|Bottom-loading|Child safety lock", 4.4, 290),
        };

        // Id is intentionally left unset: Product.Id is configured as a SQL
        // Server IDENTITY column by convention (int primary key), so the
        // database generates it on insert. Assigning explicit Id values here
        // causes "Cannot insert explicit value for identity column" at
        // runtime unless IDENTITY_INSERT is toggled on - simplest fix is to
        // just not set it and let the database own it.
        var result = new List<Product>(products.Count);
        var sequence = 1;

        foreach (var p in products)
        {
            result.Add(new Product
            {
                Name = p.Name,
                Description = p.Description,
                Category = p.Category,
                Brand = p.Brand,
                Price = p.Price,
                StockQuantity = 25 + (sequence * 3 % 75),
                ImageUrl = CategoryImageUrl(p.Category),
                Features = p.Features,
                Rating = p.Rating,
                ReviewCount = p.Reviews,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            });
            sequence++;
        }

        return result;
    }

    /// <summary>
    /// Maps a catalog category to a bundled, locally-hosted SVG illustration
    /// (wwwroot/images/categories/*.svg) rather than pointing at external
    /// image URLs. Keeps the app's "no external dependencies to run" promise
    /// intact - these render instantly, offline, with no broken-image risk.
    /// Falls back to the generic placeholder for any unmapped category.
    /// </summary>
    private static string CategoryImageUrl(string category) => category switch
    {
        "Office Furniture" => "/images/categories/office-furniture.svg",
        "Conference Equipment" => "/images/categories/conference-equipment.svg",
        "Cables" => "/images/categories/cables.svg",
        "Networking" => "/images/categories/networking.svg",
        "Electronics" => "/images/categories/electronics.svg",
        "Monitors" => "/images/categories/monitors.svg",
        "Gaming" => "/images/categories/gaming.svg",
        "Laptops" => "/images/categories/laptops.svg",
        "Lighting" => "/images/categories/lighting.svg",
        "Audio" => "/images/categories/audio.svg",
        "Storage" => "/images/categories/storage.svg",
        "Office Accessories" => "/images/categories/office-accessories.svg",
        "Kitchen Appliances" => "/images/categories/kitchen-appliances.svg",
        _ => "/images/products/placeholder.svg"
    };
}
