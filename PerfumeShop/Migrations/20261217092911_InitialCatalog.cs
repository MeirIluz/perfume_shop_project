using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PerfumeShop.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    Specifications = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ColorHex = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsHidden = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DiscountPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    DiscountStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DiscountEnd = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.CheckConstraint("CK_Product_Stock", "[Stock] >= 0");
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Men" },
                    { 2, "Women" },
                    { 3, "Unisex" },
                    { 4, "Niche" },
                    { 5, "Gift Sets" }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Brand", "CategoryId", "ColorHex", "Description", "DiscountEnd", "DiscountPrice", "DiscountStart", "ImageUrl", "IsDeleted", "IsHidden", "Name", "Price", "Specifications", "Stock" },
                values: new object[,]
                {
                    { 1, "Dior", 1, "#2B4C7E", "A fresh, spicy fragrance built around bright Calabrian bergamot and a powerful ambroxan trail.", null, null, null, null, false, false, "Sauvage Eau de Toilette", 155m, "Concentration: EDT; Size: 100 ml; Top notes: Calabrian bergamot, pepper; Heart notes: Sichuan pepper, lavender, geranium, elemi; Base notes: Ambroxan, cedar, labdanum; Longevity: Long (8h+); Best season: All year", 24 },
                    { 2, "Chanel", 1, "#1F2A44", "A woody aromatic scent that opens with citrus and settles into smooth sandalwood and incense.", null, null, null, null, false, false, "Bleu de Chanel Eau de Parfum", 175m, "Concentration: EDP; Size: 100 ml; Top notes: Grapefruit, lemon, mint, pink pepper; Heart notes: Ginger, jasmine, nutmeg; Base notes: Incense, sandalwood, cedar, labdanum; Longevity: Long (8h+); Best season: All year", 18 },
                    { 3, "Giorgio Armani", 1, "#3A6EA5", "An aquatic fragrance where sea notes meet dark incense and patchouli.", null, null, null, null, false, false, "Acqua di Giò Profumo", 135m, "Concentration: Parfum; Size: 75 ml; Top notes: Sea notes, bergamot; Heart notes: Geranium, sage, rosemary; Base notes: Incense, patchouli; Longevity: Moderate (6-8h); Best season: Spring, summer", 15 },
                    { 4, "Versace", 1, "#1FA59A", "A bold, sweet fragrance with mint and green apple over a warm vanilla base.", null, null, null, null, false, false, "Eros Eau de Toilette", 110m, "Concentration: EDT; Size: 100 ml; Top notes: Mint, green apple, lemon; Heart notes: Tonka bean, ambroxan, geranium; Base notes: Vanilla, vetiver, oakmoss, cedar; Longevity: Long (8h+); Best season: Autumn, winter", 30 },
                    { 5, "Paco Rabanne", 1, "#D4A017", "A spicy leather scent with cinnamon and blood mandarin, famous for its gold-bar bottle.", null, null, null, null, false, false, "1 Million Eau de Toilette", 115m, "Concentration: EDT; Size: 100 ml; Top notes: Grapefruit, mint, blood mandarin; Heart notes: Cinnamon, spicy notes, rose; Base notes: Leather, amber, woody notes; Longevity: Long (8h+); Best season: Autumn, winter", 12 },
                    { 6, "Yves Saint Laurent", 1, "#4A4F57", "A fresh and woody fougère: crisp apple and ginger over sage and amberwood.", null, null, null, null, false, false, "Y Eau de Parfum", 150m, "Concentration: EDP; Size: 100 ml; Top notes: Apple, ginger, bergamot; Heart notes: Sage, juniper berries, geranium; Base notes: Amberwood, tonka bean, cedar, vetiver, olibanum; Longevity: Long (8h+); Best season: All year", 20 },
                    { 7, "Jean Paul Gaultier", 1, "#5B8DB8", "A classic aromatic fougère with lavender and mint over warm vanilla.", null, null, null, null, false, false, "Le Male Eau de Toilette", 105m, "Concentration: EDT; Size: 125 ml; Top notes: Lavender, mint, cardamom, bergamot, artemisia; Heart notes: Cinnamon, orange blossom, cumin; Base notes: Vanilla, tonka bean, amber, sandalwood, cedar; Longevity: Long (8h+); Best season: Autumn, winter", 0 },
                    { 8, "Chanel", 2, "#E8C872", "The legendary floral-aldehyde bouquet of rose and jasmine on a soft vanilla-sandalwood base.", null, null, null, null, false, false, "N°5 Eau de Parfum", 180m, "Concentration: EDP; Size: 100 ml; Top notes: Aldehydes, ylang-ylang, neroli, bergamot; Heart notes: Iris, jasmine, rose, lily of the valley; Base notes: Sandalwood, vanilla, amber, vetiver; Longevity: Long (8h+); Best season: Autumn, winter", 14 },
                    { 9, "Chanel", 2, "#E9A6A6", "A fresh oriental with sparkling orange and a modern patchouli heart.", null, null, null, null, false, false, "Coco Mademoiselle Eau de Parfum", 175m, "Concentration: EDP; Size: 100 ml; Top notes: Orange, mandarin, bergamot; Heart notes: Rose, jasmine, litchi; Base notes: Patchouli, vanilla, vetiver, white musk; Longevity: Long (8h+); Best season: All year", 22 },
                    { 10, "Lancôme", 2, "#D98BA0", "A sweet gourmand with iris, praline and vanilla - joyful and long-lasting.", null, null, null, null, false, false, "La Vie Est Belle Eau de Parfum", 150m, "Concentration: EDP; Size: 100 ml; Top notes: Black currant, pear; Heart notes: Iris, jasmine, orange blossom; Base notes: Praline, vanilla, patchouli, tonka bean; Longevity: Very long (10h+); Best season: Autumn, winter", 26 },
                    { 11, "Yves Saint Laurent", 2, "#3B1F3A", "An addictive night scent of black coffee, white flowers and vanilla.", null, null, null, null, false, false, "Black Opium Eau de Parfum", 145m, "Concentration: EDP; Size: 90 ml; Top notes: Pear, pink pepper, orange blossom; Heart notes: Coffee, jasmine, bitter almond, licorice; Base notes: Vanilla, patchouli, cedar, cashmere wood; Longevity: Long (8h+); Best season: Autumn, winter", 19 },
                    { 12, "Dior", 2, "#F2C94C", "A luminous floral bouquet of jasmine, rose and ylang-ylang.", null, null, null, null, false, false, "J'adore Eau de Parfum", 165m, "Concentration: EDP; Size: 100 ml; Top notes: Pear, melon, magnolia, peach, mandarin; Heart notes: Jasmine, lily of the valley, tuberose, rose; Base notes: Musk, vanilla, cedar, blackberry; Longevity: Long (8h+); Best season: Spring, summer", 17 },
                    { 13, "Gucci", 2, "#F4B6C2", "A rich white-floral garden of tuberose and jasmine.", null, null, null, null, false, false, "Bloom Eau de Parfum", 140m, "Concentration: EDP; Size: 100 ml; Top notes: Tuberose, jasmine; Heart notes: Rangoon creeper; Base notes: Orris root, sandalwood; Longevity: Moderate (6-8h); Best season: Spring", 11 },
                    { 14, "Viktor&Rolf", 2, "#F28DB2", "An explosion of flowers - orchid, jasmine and rose - over sweet patchouli.", null, null, null, null, false, false, "Flowerbomb Eau de Parfum", 170m, "Concentration: EDP; Size: 100 ml; Top notes: Tea, bergamot, osmanthus; Heart notes: Orchid, jasmine, freesia, rose; Base notes: Patchouli, musk; Longevity: Long (8h+); Best season: All year", 9 },
                    { 15, "Marc Jacobs", 2, "#F7E8A4", "A light, playful floral with wild strawberry and violet.", null, null, null, null, false, true, "Daisy Eau de Toilette", 115m, "Concentration: EDT; Size: 100 ml; Top notes: Strawberry, violet leaf, blood grapefruit; Heart notes: Gardenia, violet, jasmine; Base notes: Musk, vanilla, white woods; Longevity: Short (4-6h); Best season: Spring, summer", 16 },
                    { 16, "Calvin Klein", 3, "#C9D6C3", "The iconic clean citrus fragrance made to be shared.", null, null, null, null, false, false, "CK One Eau de Toilette", 65m, "Concentration: EDT; Size: 200 ml; Top notes: Lemon, bergamot, pineapple, mandarin, cardamom, papaya; Heart notes: Lily of the valley, jasmine, violet, nutmeg, rose; Base notes: Musk, cedar, sandalwood, oakmoss, amber; Longevity: Short (4-6h); Best season: Summer", 40 },
                    { 17, "Jo Malone London", 3, "#A9B9A1", "A breezy coastal scent of sea salt, sage and mineral notes.", null, null, null, null, false, false, "Wood Sage & Sea Salt Cologne", 160m, "Concentration: Cologne; Size: 100 ml; Top notes: Ambrette seeds; Heart notes: Sea salt; Base notes: Sage, red algae, grapefruit; Longevity: Short (4-6h); Best season: Spring, summer", 13 },
                    { 18, "Le Labo", 3, "#B98B5E", "A smoky, leathery sandalwood that became a modern cult classic.", null, null, null, null, false, false, "Santal 33 Eau de Parfum", 330m, "Concentration: EDP; Size: 100 ml; Top notes: Violet accord, cardamom; Heart notes: Iris, ambrox; Base notes: Australian sandalwood, cedar, leather, papyrus; Longevity: Long (8h+); Best season: All year", 8 },
                    { 19, "Byredo", 3, "#8FA7B3", "A fresh woody scent of pine needles, incense and soft vanilla.", null, null, null, null, false, false, "Gypsy Water Eau de Parfum", 290m, "Concentration: EDP; Size: 100 ml; Top notes: Bergamot, lemon, pepper, juniper berries; Heart notes: Incense, pine needles, orris; Base notes: Amber, vanilla, sandalwood; Longevity: Moderate (6-8h); Best season: Spring, autumn", 7 },
                    { 20, "Maison Margiela", 3, "#7A4A2A", "Inspired by a Brooklyn jazz bar: rum, tobacco leaf and vanilla.", null, null, null, null, false, false, "Replica Jazz Club Eau de Toilette", 160m, "Concentration: EDT; Size: 100 ml; Top notes: Pink pepper, neroli, lemon; Heart notes: Rum, clary sage, Java vetiver; Base notes: Tobacco leaf, vanilla bean, styrax; Longevity: Moderate (6-8h); Best season: Autumn, winter", 21 },
                    { 21, "Tom Ford", 3, "#4E3524", "Rare oud with rosewood and cardamom, smooth and smoky.", null, null, null, null, false, false, "Oud Wood Eau de Parfum", 280m, "Concentration: EDP; Size: 50 ml; Top notes: Oud, rosewood, cardamom; Heart notes: Sandalwood, vetiver; Base notes: Tonka bean, amber; Longevity: Long (8h+); Best season: Autumn, winter", 6 },
                    { 22, "Maison Francis Kurkdjian", 4, "#C0392B", "A radiant amber-floral of saffron, jasmine and amberwood.", null, null, null, null, false, false, "Baccarat Rouge 540 Eau de Parfum", 325m, "Concentration: EDP; Size: 70 ml; Top notes: Saffron, jasmine; Heart notes: Amberwood, ambergris; Base notes: Fir resin, cedar; Longevity: Very long (10h+); Best season: All year", 10 },
                    { 23, "Creed", 4, "#2E3B2F", "A celebrated fruity-smoky chypre with pineapple and birch.", null, null, null, null, false, false, "Aventus Eau de Parfum", 495m, "Concentration: EDP; Size: 100 ml; Top notes: Pineapple, bergamot, black currant, apple; Heart notes: Birch, patchouli, jasmine, rose; Base notes: Musk, oakmoss, ambergris, vanilla; Longevity: Long (8h+); Best season: All year", 5 },
                    { 24, "Parfums de Marly", 4, "#6C5B7B", "A warm, spicy apple-lavender fragrance with vanilla and cardamom.", null, null, null, null, false, false, "Layton Eau de Parfum", 335m, "Concentration: EDP; Size: 125 ml; Top notes: Apple, lavender, bergamot, mandarin; Heart notes: Geranium, violet, jasmine; Base notes: Vanilla, cardamom, sandalwood, pepper, patchouli, guaiac wood; Longevity: Very long (10h+); Best season: Autumn, winter", 9 },
                    { 25, "Kilian Paris", 4, "#F2B5A0", "A sweet orange-blossom and marshmallow gourmand.", null, null, null, null, false, false, "Love, Don't Be Shy Eau de Parfum", 295m, "Concentration: EDP; Size: 50 ml; Top notes: Neroli, bergamot, pink pepper, coriander; Heart notes: Orange blossom, iris, jasmine, honeysuckle, rose; Base notes: Marshmallow, vanilla, caramel, musk, labdanum; Longevity: Long (8h+); Best season: Autumn, winter", 4 },
                    { 26, "Initio Parfums Privés", 4, "#5E2129", "A powerful oud with saffron, nutmeg and lavender.", null, null, null, null, false, false, "Oud for Greatness Eau de Parfum", 345m, "Concentration: EDP; Size: 90 ml; Top notes: Saffron, nutmeg, lavender; Heart notes: Agarwood (oud); Base notes: Patchouli, musk; Longevity: Very long (10h+); Best season: Autumn, winter", 0 },
                    { 27, "Dior", 5, "#34567F", "Sauvage EDT 100 ml with a 10 ml travel spray and a 75 ml shower gel.", null, null, null, null, false, false, "Sauvage Eau de Toilette Gift Set", 175m, "Concentration: EDT; Size: 110 ml; Top notes: Calabrian bergamot, pepper; Heart notes: Sichuan pepper, lavender, geranium, elemi; Base notes: Ambroxan, cedar, labdanum; Longevity: Long (8h+); Best season: All year; Set contents: 100 ml EDT, 10 ml travel spray, 75 ml shower gel", 10 },
                    { 28, "Lancôme", 5, "#E0A3B5", "La Vie Est Belle EDP 50 ml with a 10 ml travel spray and a 50 ml body lotion.", null, null, null, null, false, false, "La Vie Est Belle Gift Set", 120m, "Concentration: EDP; Size: 60 ml; Top notes: Black currant, pear; Heart notes: Iris, jasmine, orange blossom; Base notes: Praline, vanilla, patchouli, tonka bean; Longevity: Very long (10h+); Best season: Autumn, winter; Set contents: 50 ml EDP, 10 ml travel spray, 50 ml body lotion", 12 },
                    { 29, "Versace", 5, "#26B5A8", "Eros EDT 100 ml with a 10 ml travel spray and a 150 ml shower gel.", null, null, null, null, false, false, "Eros Eau de Toilette Gift Set", 125m, "Concentration: EDT; Size: 110 ml; Top notes: Mint, green apple, lemon; Heart notes: Tonka bean, ambroxan, geranium; Base notes: Vanilla, vetiver, oakmoss, cedar; Longevity: Long (8h+); Best season: Autumn, winter; Set contents: 100 ml EDT, 10 ml travel spray, 150 ml shower gel", 14 },
                    { 30, "Maison Margiela", 5, "#B7A58C", "Ten 2 ml minis to try the Replica collection before choosing a full bottle.", null, null, null, null, false, false, "Replica Discovery Set", 45m, "Concentration: EDT; Size: 10 x 2 ml; Includes: Jazz Club, Lazy Sunday Morning, By the Fireplace, Beach Walk, Bubble Bath, Coffee Break, Sailing Day, Under the Lemon Trees, When the Rain Stops, Autumn Vibes; Longevity: Varies by scent; Best season: All year", 25 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
