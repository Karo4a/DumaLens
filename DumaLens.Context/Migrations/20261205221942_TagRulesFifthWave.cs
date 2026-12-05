using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesFifthWave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("be132d8b-75e5-5726-bcc8-8fb82d4c2caa"),
                column: "ExcludePattern",
                value: "налогоплательщик|упрощенн[а-яё]*\\s+систем");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("be132d8b-75e5-5726-bcc8-8fb82d4c2caa"),
                column: "ExcludePattern",
                value: null);
        }
    }
}