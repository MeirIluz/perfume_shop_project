using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PerfumeShop.Migrations
{
    /// <inheritdoc />
    public partial class AddAccords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Accords",
                table: "Products",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                column: "Accords",
                value: "fresh spicy:100, amber:75, citrus:70, aromatic:60, warm spicy:50, woody:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                column: "Accords",
                value: "citrus:100, woody:80, amber:60, aromatic:55, warm spicy:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                column: "Accords",
                value: "marine:100, aromatic:75, citrus:60, woody:55, smoky:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                column: "Accords",
                value: "vanilla:100, fresh:80, aromatic:70, green:60, sweet:55, fruity:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                column: "Accords",
                value: "warm spicy:100, sweet:85, leather:70, citrus:50, amber:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6,
                column: "Accords",
                value: "fresh spicy:100, aromatic:85, woody:70, fruity:55, amber:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7,
                column: "Accords",
                value: "aromatic:100, vanilla:85, warm spicy:75, lavender:70, fresh spicy:55");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 8,
                column: "Accords",
                value: "aldehydic:100, floral:90, powdery:75, woody:55, citrus:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 9,
                column: "Accords",
                value: "citrus:100, patchouli:85, rose:75, woody:60, floral:55");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 10,
                column: "Accords",
                value: "sweet:100, vanilla:90, powdery:70, fruity:60, floral:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 11,
                column: "Accords",
                value: "coffee:100, vanilla:90, sweet:85, white floral:60, warm spicy:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 12,
                column: "Accords",
                value: "white floral:100, floral:90, fruity:70, sweet:55, fresh:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 13,
                column: "Accords",
                value: "white floral:100, tuberose:90, floral:75, powdery:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 14,
                column: "Accords",
                value: "floral:100, patchouli:80, sweet:75, powdery:60, white floral:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 15,
                column: "Accords",
                value: "floral:100, fruity:80, fresh:65, musky:55, sweet:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 16,
                column: "Accords",
                value: "citrus:100, fresh:85, aromatic:70, green:60, floral:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 17,
                column: "Accords",
                value: "marine:100, salty:85, aromatic:70, woody:55, fresh:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 18,
                column: "Accords",
                value: "woody:100, leather:80, powdery:65, warm spicy:55, smoky:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 19,
                column: "Accords",
                value: "woody:100, fresh spicy:75, citrus:65, vanilla:55, smoky:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 20,
                column: "Accords",
                value: "sweet:100, tobacco:90, boozy:85, vanilla:75, warm spicy:55");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 21,
                column: "Accords",
                value: "oud:100, woody:85, warm spicy:65, amber:55, smoky:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 22,
                column: "Accords",
                value: "amber:100, woody:80, warm spicy:60, metallic:55, sweet:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 23,
                column: "Accords",
                value: "fruity:100, woody:80, smoky:70, fresh:60, musky:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 24,
                column: "Accords",
                value: "vanilla:100, fruity:80, aromatic:70, warm spicy:65, woody:55");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 25,
                column: "Accords",
                value: "sweet:100, vanilla:90, white floral:75, citrus:55, musky:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 26,
                column: "Accords",
                value: "oud:100, warm spicy:85, woody:75, aromatic:55, smoky:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 27,
                column: "Accords",
                value: "fresh spicy:100, amber:75, citrus:70, aromatic:60, warm spicy:50, woody:45");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 28,
                column: "Accords",
                value: "sweet:100, vanilla:90, powdery:70, fruity:60, floral:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 29,
                column: "Accords",
                value: "vanilla:100, fresh:80, aromatic:70, green:60, sweet:55, fruity:50");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 30,
                column: "Accords",
                value: "fresh:80, woody:75, sweet:65, floral:60, warm spicy:55");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Accords",
                table: "Products");
        }
    }
}
