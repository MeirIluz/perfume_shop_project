using PerfumeShop.Models;

namespace PerfumeShop.Data;

// Starting catalog, written into the first migration (HasData).
// Notes are the publicly listed scent pyramids; prices are typical retail in USD.
public static class SeedData
{
    public static readonly Category[] Categories =
    {
        new() { Id = 1, Name = "Men" },
        new() { Id = 2, Name = "Women" },
        new() { Id = 3, Name = "Unisex" },
        new() { Id = 4, Name = "Niche" },
        new() { Id = 5, Name = "Gift Sets" },
    };

    // Main accords per product id (strength 1-100), in the style of fragrance sites' accord bars
    private static readonly Dictionary<int, string> AccordsById = new()
    {
        [1] = "fresh spicy:100, amber:75, citrus:70, aromatic:60, warm spicy:50, woody:45",
        [2] = "citrus:100, woody:80, amber:60, aromatic:55, warm spicy:50",
        [3] = "marine:100, aromatic:75, citrus:60, woody:55, smoky:45",
        [4] = "vanilla:100, fresh:80, aromatic:70, green:60, sweet:55, fruity:50",
        [5] = "warm spicy:100, sweet:85, leather:70, citrus:50, amber:45",
        [6] = "fresh spicy:100, aromatic:85, woody:70, fruity:55, amber:50",
        [7] = "aromatic:100, vanilla:85, warm spicy:75, lavender:70, fresh spicy:55",
        [8] = "aldehydic:100, floral:90, powdery:75, woody:55, citrus:45",
        [9] = "citrus:100, patchouli:85, rose:75, woody:60, floral:55",
        [10] = "sweet:100, vanilla:90, powdery:70, fruity:60, floral:50",
        [11] = "coffee:100, vanilla:90, sweet:85, white floral:60, warm spicy:45",
        [12] = "white floral:100, floral:90, fruity:70, sweet:55, fresh:45",
        [13] = "white floral:100, tuberose:90, floral:75, powdery:50",
        [14] = "floral:100, patchouli:80, sweet:75, powdery:60, white floral:50",
        [15] = "floral:100, fruity:80, fresh:65, musky:55, sweet:45",
        [16] = "citrus:100, fresh:85, aromatic:70, green:60, floral:45",
        [17] = "marine:100, salty:85, aromatic:70, woody:55, fresh:50",
        [18] = "woody:100, leather:80, powdery:65, warm spicy:55, smoky:45",
        [19] = "woody:100, fresh spicy:75, citrus:65, vanilla:55, smoky:45",
        [20] = "sweet:100, tobacco:90, boozy:85, vanilla:75, warm spicy:55",
        [21] = "oud:100, woody:85, warm spicy:65, amber:55, smoky:45",
        [22] = "amber:100, woody:80, warm spicy:60, metallic:55, sweet:50",
        [23] = "fruity:100, woody:80, smoky:70, fresh:60, musky:50",
        [24] = "vanilla:100, fruity:80, aromatic:70, warm spicy:65, woody:55",
        [25] = "sweet:100, vanilla:90, white floral:75, citrus:55, musky:50",
        [26] = "oud:100, warm spicy:85, woody:75, aromatic:55, smoky:45",
        [27] = "fresh spicy:100, amber:75, citrus:70, aromatic:60, warm spicy:50, woody:45",
        [28] = "sweet:100, vanilla:90, powdery:70, fruity:60, floral:50",
        [29] = "vanilla:100, fresh:80, aromatic:70, green:60, sweet:55, fruity:50",
        [30] = "fresh:80, woody:75, sweet:65, floral:60, warm spicy:55",
    };

    static SeedData()
    {
        // Photos live in wwwroot/images/products/{id}.png; gift sets reuse their perfume's photo
        var photoOf = new Dictionary<int, int> { [27] = 1, [28] = 10, [29] = 4, [30] = 20 };
        foreach (var p in Products)
        {
            p.Accords = AccordsById[p.Id];
            p.ImageUrl = $"/images/products/{photoOf.GetValueOrDefault(p.Id, p.Id)}.png";
        }
    }

    private static string Specs(string conc, int ml, string top, string heart, string baseNotes, string longevity, string season) =>
        $"Concentration: {conc}; Size: {ml} ml; Top notes: {top}; Heart notes: {heart}; Base notes: {baseNotes}; Longevity: {longevity}; Best season: {season}";

    private static Product P(int id, string name, string brand, int cat, decimal price, int stock, string color, string desc, string specs, bool hidden = false) =>
        new() { Id = id, Name = name, Brand = brand, CategoryId = cat, Price = price, Stock = stock, ColorHex = color, Description = desc, Specifications = specs, IsHidden = hidden };

    public static readonly Product[] Products =
    {
        // ---- Men ----
        P(1, "Sauvage Eau de Toilette", "Dior", 1, 155m, 24, "#2B4C7E",
            "A fresh, spicy fragrance built around bright Calabrian bergamot and a powerful ambroxan trail.",
            Specs("EDT", 100, "Calabrian bergamot, pepper", "Sichuan pepper, lavender, geranium, elemi", "Ambroxan, cedar, labdanum", "Long (8h+)", "All year")),
        P(2, "Bleu de Chanel Eau de Parfum", "Chanel", 1, 175m, 18, "#1F2A44",
            "A woody aromatic scent that opens with citrus and settles into smooth sandalwood and incense.",
            Specs("EDP", 100, "Grapefruit, lemon, mint, pink pepper", "Ginger, jasmine, nutmeg", "Incense, sandalwood, cedar, labdanum", "Long (8h+)", "All year")),
        P(3, "Acqua di GiÃ² Profumo", "Giorgio Armani", 1, 135m, 15, "#3A6EA5",
            "An aquatic fragrance where sea notes meet dark incense and patchouli.",
            Specs("Parfum", 75, "Sea notes, bergamot", "Geranium, sage, rosemary", "Incense, patchouli", "Moderate (6-8h)", "Spring, summer")),
        P(4, "Eros Eau de Toilette", "Versace", 1, 110m, 30, "#1FA59A",
            "A bold, sweet fragrance with mint and green apple over a warm vanilla base.",
            Specs("EDT", 100, "Mint, green apple, lemon", "Tonka bean, ambroxan, geranium", "Vanilla, vetiver, oakmoss, cedar", "Long (8h+)", "Autumn, winter")),
        P(5, "1 Million Eau de Toilette", "Paco Rabanne", 1, 115m, 12, "#D4A017",
            "A spicy leather scent with cinnamon and blood mandarin, famous for its gold-bar bottle.",
            Specs("EDT", 100, "Grapefruit, mint, blood mandarin", "Cinnamon, spicy notes, rose", "Leather, amber, woody notes", "Long (8h+)", "Autumn, winter")),
        P(6, "Y Eau de Parfum", "Yves Saint Laurent", 1, 150m, 20, "#4A4F57",
            "A fresh and woody fougÃ¨re: crisp apple and ginger over sage and amberwood.",
            Specs("EDP", 100, "Apple, ginger, bergamot", "Sage, juniper berries, geranium", "Amberwood, tonka bean, cedar, vetiver, olibanum", "Long (8h+)", "All year")),
        P(7, "Le Male Eau de Toilette", "Jean Paul Gaultier", 1, 105m, 0, "#5B8DB8",
            "A classic aromatic fougÃ¨re with lavender and mint over warm vanilla.",
            Specs("EDT", 125, "Lavender, mint, cardamom, bergamot, artemisia", "Cinnamon, orange blossom, cumin", "Vanilla, tonka bean, amber, sandalwood, cedar", "Long (8h+)", "Autumn, winter")),

        // ---- Women ----
        P(8, "NÂ°5 Eau de Parfum", "Chanel", 2, 180m, 14, "#E8C872",
            "The legendary floral-aldehyde bouquet of rose and jasmine on a soft vanilla-sandalwood base.",
            Specs("EDP", 100, "Aldehydes, ylang-ylang, neroli, bergamot", "Iris, jasmine, rose, lily of the valley", "Sandalwood, vanilla, amber, vetiver", "Long (8h+)", "Autumn, winter")),
        P(9, "Coco Mademoiselle Eau de Parfum", "Chanel", 2, 175m, 22, "#E9A6A6",
            "A fresh oriental with sparkling orange and a modern patchouli heart.",
            Specs("EDP", 100, "Orange, mandarin, bergamot", "Rose, jasmine, litchi", "Patchouli, vanilla, vetiver, white musk", "Long (8h+)", "All year")),
        P(10, "La Vie Est Belle Eau de Parfum", "LancÃ´me", 2, 150m, 26, "#D98BA0",
            "A sweet gourmand with iris, praline and vanilla - joyful and long-lasting.",
            Specs("EDP", 100, "Black currant, pear", "Iris, jasmine, orange blossom", "Praline, vanilla, patchouli, tonka bean", "Very long (10h+)", "Autumn, winter")),
        P(11, "Black Opium Eau de Parfum", "Yves Saint Laurent", 2, 145m, 19, "#3B1F3A",
            "An addictive night scent of black coffee, white flowers and vanilla.",
            Specs("EDP", 90, "Pear, pink pepper, orange blossom", "Coffee, jasmine, bitter almond, licorice", "Vanilla, patchouli, cedar, cashmere wood", "Long (8h+)", "Autumn, winter")),
        P(12, "J'adore Eau de Parfum", "Dior", 2, 165m, 17, "#F2C94C",
            "A luminous floral bouquet of jasmine, rose and ylang-ylang.",
            Specs("EDP", 100, "Pear, melon, magnolia, peach, mandarin", "Jasmine, lily of the valley, tuberose, rose", "Musk, vanilla, cedar, blackberry", "Long (8h+)", "Spring, summer")),
        P(13, "Bloom Eau de Parfum", "Gucci", 2, 140m, 11, "#F4B6C2",
            "A rich white-floral garden of tuberose and jasmine.",
            Specs("EDP", 100, "Tuberose, jasmine", "Rangoon creeper", "Orris root, sandalwood", "Moderate (6-8h)", "Spring")),
        P(14, "Flowerbomb Eau de Parfum", "Viktor&Rolf", 2, 170m, 9, "#F28DB2",
            "An explosion of flowers - orchid, jasmine and rose - over sweet patchouli.",
            Specs("EDP", 100, "Tea, bergamot, osmanthus", "Orchid, jasmine, freesia, rose", "Patchouli, musk", "Long (8h+)", "All year")),
        P(15, "Daisy Eau de Toilette", "Marc Jacobs", 2, 115m, 16, "#F7E8A4",
            "A light, playful floral with wild strawberry and violet.",
            Specs("EDT", 100, "Strawberry, violet leaf, blood grapefruit", "Gardenia, violet, jasmine", "Musk, vanilla, white woods", "Short (4-6h)", "Spring, summer"),
            hidden: true),

        // ---- Unisex ----
        P(16, "CK One Eau de Toilette", "Calvin Klein", 3, 65m, 40, "#C9D6C3",
            "The iconic clean citrus fragrance made to be shared.",
            Specs("EDT", 200, "Lemon, bergamot, pineapple, mandarin, cardamom, papaya", "Lily of the valley, jasmine, violet, nutmeg, rose", "Musk, cedar, sandalwood, oakmoss, amber", "Short (4-6h)", "Summer")),
        P(17, "Wood Sage & Sea Salt Cologne", "Jo Malone London", 3, 160m, 13, "#A9B9A1",
            "A breezy coastal scent of sea salt, sage and mineral notes.",
            Specs("Cologne", 100, "Ambrette seeds", "Sea salt", "Sage, red algae, grapefruit", "Short (4-6h)", "Spring, summer")),
        P(18, "Santal 33 Eau de Parfum", "Le Labo", 3, 330m, 8, "#B98B5E",
            "A smoky, leathery sandalwood that became a modern cult classic.",
            Specs("EDP", 100, "Violet accord, cardamom", "Iris, ambrox", "Australian sandalwood, cedar, leather, papyrus", "Long (8h+)", "All year")),
        P(19, "Gypsy Water Eau de Parfum", "Byredo", 3, 290m, 7, "#8FA7B3",
            "A fresh woody scent of pine needles, incense and soft vanilla.",
            Specs("EDP", 100, "Bergamot, lemon, pepper, juniper berries", "Incense, pine needles, orris", "Amber, vanilla, sandalwood", "Moderate (6-8h)", "Spring, autumn")),
        P(20, "Replica Jazz Club Eau de Toilette", "Maison Margiela", 3, 160m, 21, "#7A4A2A",
            "Inspired by a Brooklyn jazz bar: rum, tobacco leaf and vanilla.",
            Specs("EDT", 100, "Pink pepper, neroli, lemon", "Rum, clary sage, Java vetiver", "Tobacco leaf, vanilla bean, styrax", "Moderate (6-8h)", "Autumn, winter")),
        P(21, "Oud Wood Eau de Parfum", "Tom Ford", 3, 280m, 6, "#4E3524",
            "Rare oud with rosewood and cardamom, smooth and smoky.",
            Specs("EDP", 50, "Oud, rosewood, cardamom", "Sandalwood, vetiver", "Tonka bean, amber", "Long (8h+)", "Autumn, winter")),

        // ---- Niche ----
        P(22, "Baccarat Rouge 540 Eau de Parfum", "Maison Francis Kurkdjian", 4, 325m, 10, "#C0392B",
            "A radiant amber-floral of saffron, jasmine and amberwood.",
            Specs("EDP", 70, "Saffron, jasmine", "Amberwood, ambergris", "Fir resin, cedar", "Very long (10h+)", "All year")),
        P(23, "Aventus Eau de Parfum", "Creed", 4, 495m, 5, "#2E3B2F",
            "A celebrated fruity-smoky chypre with pineapple and birch.",
            Specs("EDP", 100, "Pineapple, bergamot, black currant, apple", "Birch, patchouli, jasmine, rose", "Musk, oakmoss, ambergris, vanilla", "Long (8h+)", "All year")),
        P(24, "Layton Eau de Parfum", "Parfums de Marly", 4, 335m, 9, "#6C5B7B",
            "A warm, spicy apple-lavender fragrance with vanilla and cardamom.",
            Specs("EDP", 125, "Apple, lavender, bergamot, mandarin", "Geranium, violet, jasmine", "Vanilla, cardamom, sandalwood, pepper, patchouli, guaiac wood", "Very long (10h+)", "Autumn, winter")),
        P(25, "Love, Don't Be Shy Eau de Parfum", "Kilian Paris", 4, 295m, 4, "#F2B5A0",
            "A sweet orange-blossom and marshmallow gourmand.",
            Specs("EDP", 50, "Neroli, bergamot, pink pepper, coriander", "Orange blossom, iris, jasmine, honeysuckle, rose", "Marshmallow, vanilla, caramel, musk, labdanum", "Long (8h+)", "Autumn, winter")),
        P(26, "Oud for Greatness Eau de Parfum", "Initio Parfums PrivÃ©s", 4, 345m, 0, "#5E2129",
            "A powerful oud with saffron, nutmeg and lavender.",
            Specs("EDP", 90, "Saffron, nutmeg, lavender", "Agarwood (oud)", "Patchouli, musk", "Very long (10h+)", "Autumn, winter")),

        // ---- Gift Sets ----
        P(27, "Sauvage Eau de Toilette Gift Set", "Dior", 5, 175m, 10, "#34567F",
            "Sauvage EDT 100 ml with a 10 ml travel spray and a 75 ml shower gel.",
            Specs("EDT", 110, "Calabrian bergamot, pepper", "Sichuan pepper, lavender, geranium, elemi", "Ambroxan, cedar, labdanum", "Long (8h+)", "All year") + "; Set contents: 100 ml EDT, 10 ml travel spray, 75 ml shower gel"),
        P(28, "La Vie Est Belle Gift Set", "LancÃ´me", 5, 120m, 12, "#E0A3B5",
            "La Vie Est Belle EDP 50 ml with a 10 ml travel spray and a 50 ml body lotion.",
            Specs("EDP", 60, "Black currant, pear", "Iris, jasmine, orange blossom", "Praline, vanilla, patchouli, tonka bean", "Very long (10h+)", "Autumn, winter") + "; Set contents: 50 ml EDP, 10 ml travel spray, 50 ml body lotion"),
        P(29, "Eros Eau de Toilette Gift Set", "Versace", 5, 125m, 14, "#26B5A8",
            "Eros EDT 100 ml with a 10 ml travel spray and a 150 ml shower gel.",
            Specs("EDT", 110, "Mint, green apple, lemon", "Tonka bean, ambroxan, geranium", "Vanilla, vetiver, oakmoss, cedar", "Long (8h+)", "Autumn, winter") + "; Set contents: 100 ml EDT, 10 ml travel spray, 150 ml shower gel"),
        P(30, "Replica Discovery Set", "Maison Margiela", 5, 45m, 25, "#B7A58C",
            "Ten 2 ml minis to try the Replica collection before choosing a full bottle.",
            "Concentration: EDT; Size: 10 x 2 ml; Includes: Jazz Club, Lazy Sunday Morning, By the Fireplace, Beach Walk, Bubble Bath, Coffee Break, Sailing Day, Under the Lemon Trees, When the Rain Stops, Autumn Vibes; Longevity: Varies by scent; Best season: All year"),
    };
}
