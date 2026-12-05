using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesThirdWave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c907ce68-2e2a-565e-940b-13fdccccc4ea"),
                column: "ExcludePattern",
                value: "дактилоскопическ|персонифицированн|бюджетн[а-яё]*\\s+кодекс");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c907ce68-2e2a-565e-940b-13fdccccc4ea"),
                column: "ExcludePattern",
                value: null);
        }
    }
}