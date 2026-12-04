using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class SozdBranchesRawLabelNotUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BillLegalBranch_BillId_RawLabel",
                table: "BillLegalBranches");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_BillLegalBranch_BillId_RawLabel",
                table: "BillLegalBranches",
                columns: new[] { "BillId", "RawLabel" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");
        }
    }
}