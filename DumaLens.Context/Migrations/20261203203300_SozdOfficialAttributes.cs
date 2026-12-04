using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class SozdOfficialAttributes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BillLegalBranches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    RawLabel = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    TopCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    Source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillLegalBranches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BillLegalBranches_Bills_BillId",
                        column: x => x.BillId,
                        principalTable: "Bills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BillOfficialAttributes",
                columns: table => new
                {
                    BillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Form = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ResponsibleCommittee = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ProfileCommittee = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ProgramMembership = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillOfficialAttributes", x => x.BillId);
                    table.ForeignKey(
                        name: "FK_BillOfficialAttributes_Bills_BillId",
                        column: x => x.BillId,
                        principalTable: "Bills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BillThematicBlocks",
                columns: table => new
                {
                    BillId = table.Column<Guid>(type: "uuid", nullable: false),
                    TopicId = table.Column<int>(type: "integer", nullable: true),
                    TopicName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillThematicBlocks", x => x.BillId);
                    table.ForeignKey(
                        name: "FK_BillThematicBlocks_Bills_BillId",
                        column: x => x.BillId,
                        principalTable: "Bills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassifierCodes",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    ParentCode = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassifierCodes", x => x.Code);
                });

            migrationBuilder.InsertData(
                table: "ClassifierCodes",
                columns: new[] { "Code", "Level", "Name", "ParentCode", "Source", "Version" },
                values: new object[,]
                {
                    { "010.000.000", 1, "Конституционный строй", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "020.000.000", 1, "Основы государственного управления", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "030.000.000", 1, "Гражданское право", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "040.000.000", 1, "Семья", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "050.000.000", 1, "Жилище", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "060.000.000", 1, "Труд и занятость населения", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "070.000.000", 1, "Социальное обеспечение и социальное страхование", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "080.000.000", 1, "Финансы", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "090.000.000", 1, "Хозяйственная деятельность", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "100.000.000", 1, "Внешнеэкономическая деятельность. Таможенное дело", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "110.000.000", 1, "Природные ресурсы и охрана окружающей природной среды", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "120.000.000", 1, "Информация и информатизация", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "130.000.000", 1, "Образование. Наука. Культура", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "140.000.000", 1, "Здравоохранение. Физическая культура и спорт. Туризм", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "150.000.000", 1, "Оборона", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "160.000.000", 1, "Безопасность и охрана правопорядка", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "170.000.000", 1, "Уголовное право. Исполнение наказаний", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "180.000.000", 1, "Правосудие", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "190.000.000", 1, "Прокуратура. Органы юстиции. Адвокатура. Нотариат", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" },
                    { "200.000.000", 1, "Международные отношения. Международное право", null, "Указ Президента РФ от 15.03.2000 № 511", "ред. 2005" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BillLegalBranch_BillId_Code",
                table: "BillLegalBranches",
                columns: new[] { "BillId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BillLegalBranch_BillId_RawLabel",
                table: "BillLegalBranches",
                columns: new[] { "BillId", "RawLabel" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BillLegalBranch_Code",
                table: "BillLegalBranches",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_BillLegalBranch_TopCode",
                table: "BillLegalBranches",
                column: "TopCode");

            migrationBuilder.CreateIndex(
                name: "IX_BillThematicBlock_TopicId",
                table: "BillThematicBlocks",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassifierCode_ParentCode",
                table: "ClassifierCodes",
                column: "ParentCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BillLegalBranches");

            migrationBuilder.DropTable(
                name: "BillOfficialAttributes");

            migrationBuilder.DropTable(
                name: "BillThematicBlocks");

            migrationBuilder.DropTable(
                name: "ClassifierCodes");
        }
    }
}