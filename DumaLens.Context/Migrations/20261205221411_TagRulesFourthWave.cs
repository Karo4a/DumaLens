using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesFourthWave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("15e8f9a9-8435-51a9-8e80-21da71968107"),
                column: "ExcludePattern",
                value: "военн[а-яё]*\\s+сбор|заготовк|сбор[а-яё]*\\s+(?:информаци|документ|подписей|данных|недревесн|пищевых|лесных)|розыск");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("b07bd1a3-ab42-58e5-8fba-4d557f066af2"),
                column: "ExcludePattern",
                value: "военн[а-яё]*\\s+сбор|заготовк|сбор[а-яё]*\\s+(?:информаци|документ|подписей|данных|недревесн|пищевых|лесных)|розыск");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("15e8f9a9-8435-51a9-8e80-21da71968107"),
                column: "ExcludePattern",
                value: null);

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("b07bd1a3-ab42-58e5-8fba-4d557f066af2"),
                column: "ExcludePattern",
                value: null);
        }
    }
}