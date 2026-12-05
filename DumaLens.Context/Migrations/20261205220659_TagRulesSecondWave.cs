using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesSecondWave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("32655c61-f65c-50b1-aa10-ecb5dca3759f"),
                column: "ExcludePattern",
                value: "(?<![а-яё])налог");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("33249677-c996-5ad5-8d44-f84c05a9141d"),
                column: "ExcludePattern",
                value: "льготн[а-яё]*\\s+порядок");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c907ce68-2e2a-565e-940b-13fdccccc4ea"),
                column: "ContextStems",
                value: new[] { "въезд", "выезд", "пребыван", "проживан", "труд", "патент", "депорт", "мигрант", "квот" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d4b14bf8-f496-5cdc-b89b-95154dc32000"),
                column: "ExcludePattern",
                value: "автомобильн[а-яё]*\\s+дорог|(?<![а-яё])дорог|образовани|размещени[а-яё]*\\s+заказов|приватизаци");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("32655c61-f65c-50b1-aa10-ecb5dca3759f"),
                column: "ExcludePattern",
                value: null);

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("33249677-c996-5ad5-8d44-f84c05a9141d"),
                column: "ExcludePattern",
                value: null);

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c907ce68-2e2a-565e-940b-13fdccccc4ea"),
                column: "ContextStems",
                value: new[] { "въезд", "выезд", "пребыван", "проживан", "труд", "учет", "патент", "депорт", "мигрант", "квот", "работ", "регистрац" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d4b14bf8-f496-5cdc-b89b-95154dc32000"),
                column: "ExcludePattern",
                value: null);
        }
    }
}