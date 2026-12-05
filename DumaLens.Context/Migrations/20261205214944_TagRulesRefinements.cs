using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesRefinements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("4265b21e-ff1c-566b-a3ac-a8b3beb17b31"),
                column: "ExcludePattern",
                value: "контрактной\\s+систем|государственн[а-яё]*\\s+закуп");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("511c8758-8b2c-5959-8bfe-3e6d23566693"),
                column: "ExcludePattern",
                value: "миграц[а-яё]*\\s+(?:рыб|животн|птиц)|анадромн");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("65e4097c-0ccf-5dfb-b025-86370c4fdd0e"),
                column: "ExcludePattern",
                value: "чрезвычайн|водн[а-яё]*\\s+налог|внутреннего\\s+водного\\s+транспорта");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("4265b21e-ff1c-566b-a3ac-a8b3beb17b31"),
                column: "ExcludePattern",
                value: null);

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("511c8758-8b2c-5959-8bfe-3e6d23566693"),
                column: "ExcludePattern",
                value: null);

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("65e4097c-0ccf-5dfb-b025-86370c4fdd0e"),
                column: "ExcludePattern",
                value: "чрезвычайн");
        }
    }
}