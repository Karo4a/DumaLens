using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesRuleLevelFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("2d070be8-f47e-5b6d-af7e-d3e2e4ec81d0"),
                columns: new[] { "ContextStems", "ExcludePattern" },
                values: new object[] { new[] { "систем", "технолог", "инфраструктур", "безопасн", "ресурс", "сет", "базы", "банк" }, "комитет|ИТАР|телеграфн|телеканал|вещани|средств[а-яё]*\\s+массовой|словарн|информационн[а-яё]*\\s+(?:поддержк|обеспечени|сопровождени|открытост)" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("815952ce-de2a-50e7-ae4a-fdfa2d42ddd3"),
                column: "ExcludePattern",
                value: "компенсац[а-яё]*\\s+морального\\s+вреда|(?<![а-яё])вознаграждени");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d03947eb-6176-5ab2-b48e-a3738c885a1b"),
                column: "ExcludePattern",
                value: "смягч|ослаблени|усилени[а-яё]*\\s+гаранти");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("2d070be8-f47e-5b6d-af7e-d3e2e4ec81d0"),
                columns: new[] { "ContextStems", "ExcludePattern" },
                values: new object[] { new[] { "систем", "технолог", "инфраструктур", "безопасн", "ресурс", "сет", "обеспечени", "продукци", "услуг", "базы", "банк" }, "комитет|ИТАР|телеграфн|телеканал|вещани|средств[а-яё]*\\s+массовой|словарн" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("815952ce-de2a-50e7-ae4a-fdfa2d42ddd3"),
                column: "ExcludePattern",
                value: null);

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d03947eb-6176-5ab2-b48e-a3738c885a1b"),
                column: "ExcludePattern",
                value: "смягч|ослаблени");
        }
    }
}