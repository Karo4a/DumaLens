using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DumaLens.Context.Migrations
{
    /// <inheritdoc />
    public partial class TagRulesPrecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string[]>(
                name: "ContextStems",
                table: "TagRules",
                type: "text[]",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContextWindow",
                table: "TagRules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ExcludePattern",
                table: "TagRules",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Weight",
                table: "TagRules",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 1.0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Confidence",
                table: "BillTags",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EvidenceCount",
                table: "BillTags",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Временный DEFAULT нужен только для заполнения существующих строк;
            // в схеме его быть не должно: модель значения по умолчанию не задаёт.
            migrationBuilder.Sql("ALTER TABLE \"TagRules\" ALTER COLUMN \"ContextWindow\" DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"BillTags\" ALTER COLUMN \"EvidenceCount\" DROP DEFAULT;");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("008e2760-709e-5843-96e0-2d31cdfd8ef1"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { new[] { "ресурс", "территори", "парк", "комплекс", "богатств", "сред", "охране", "охраны", "надзор", "заповедн" }, 4, "природн[а-яё]*\\s+(?:характера|газа|газ)|чрезвычайн|комитет", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("0242862f-0a99-5a49-963b-c2f9b9356636"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("08faa142-7a4a-582e-9db4-8174833f6d01"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Pattern", "Weight" },
                values: new object[] { null, 0, null, "v1.2", "освобожд[а-яё]*\\s+от\\s+(?:уголовн|административн|дисциплинарн)[а-яё]*\\s+ответственност", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("15e8f9a9-8435-51a9-8e80-21da71968107"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("2057911f-fecd-5b9a-80c3-0478e34060d0"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Pattern", "Weight" },
                values: new object[] { new[] { "деятельност", "орган", "систем", "оператор", "эксперт", "организац", "национальн", "техосмотр", "вещани", "научн" }, 3, "журналист|без\\s+аккредитаци|образовательн[а-яё]*\\s+программ|ответственност", "v1.2", "(?<![а-яё])аккредитаци", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("21a3b6a5-e0f5-5a42-a177-db1afed62588"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Pattern", "Weight" },
                values: new object[] { null, 0, null, "v1.2", "финансов[а-яё]*\\s+обеспечени", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("21f530c7-b206-5888-ae6c-af75f0ea93db"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("2d070be8-f47e-5b6d-af7e-d3e2e4ec81d0"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { new[] { "систем", "технолог", "инфраструктур", "безопасн", "ресурс", "сет", "обеспечени", "продукци", "услуг", "базы", "банк" }, 3, "комитет|ИТАР|телеграфн|телеканал|вещани|средств[а-яё]*\\s+массовой|словарн", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("32655c61-f65c-50b1-aa10-ecb5dca3759f"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("32c62f31-fcff-568a-a52c-9eb04c0f5608"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("33249677-c996-5ad5-8d44-f84c05a9141d"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("39844144-cbcf-5d9c-8903-de48e895ae75"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, "без\\s+лицензи|лицензионн[а-яё]*\\s+требовани|ответственност|правонарушени|пошлин", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("3b89daa2-f6c2-5950-a4c0-fd6d50fe00ba"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("40815f63-f84f-5deb-af29-c154b6fade5b"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("44291c29-99fb-5e62-a96b-09f7f2414e26"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, "(?:исключени|отмен|сняти)[а-яё]*\\s+(?:из\\s+)?запрет", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("530993ad-9ab2-586f-a1de-ee1aa4f77a63"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { new[] { "экономик", "технолог", "платформ", "рынк", "актив", "рубл", "трансформац", "услуг", "прав", "валют", "инновац", "финансов" }, 3, "поправк|отклонённ|телеканал|вещани|министром", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("5352582b-a28f-551b-9cfd-cbb83d116c60"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Pattern", "Weight" },
                values: new object[] { null, 0, null, "v1.2", "персональн[а-яё]*\\s+данн", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("5ac8e4d4-1928-5a9b-8ca8-15db25ef5d29"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, "зачислени[а-яё]*[^.]{0,40}(?:штраф|взыскан)|(?:штраф|взыскан)[а-яё]*[^.]{0,40}зачислени", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("65e4097c-0ccf-5dfb-b025-86370c4fdd0e"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { new[] { "объект", "ресурс", "кодекс", "охран", "бассейн", "снабжен", "отведен" }, 4, "чрезвычайн", "v1.2", 0.9m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("690bb95d-656f-58c1-bba2-14f94f9c78de"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("77154775-2f80-59bc-8110-585b98aa38f6"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, "^(?!.*Бюджетн[а-яё]*\\s+кодекс)(?=.*налог).*?(?:зачислени|распределени|перераспределени|поступлени|подлежащ|ставк)[а-яё]*[^.]{0,60}(?:налог|сбор)", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("7ed51734-8ede-5f1d-aa62-bf7fe487eaa1"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("815952ce-de2a-50e7-ae4a-fdfa2d42ddd3"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 0.9m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("89a6aad0-4421-57ce-97f3-254b4bb57b52"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Pattern", "Weight" },
                values: new object[] { null, 0, null, "v1.2", "(?<![а-яё])субсиди(?:й|я|ю|и|ей|ям|ями|ях)(?![а-яё])", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("9d7e2e84-12d8-5ad6-9953-14664cbf8641"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("a68622ec-5e04-56a2-981e-59cc6101c3d6"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, "смягч[а-яё]*\\s+(?:ограничени|требовани|услови)|исключени[а-яё]*\\s+возможности\\s+смягчени", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("b07bd1a3-ab42-58e5-8fba-4d557f066af2"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("be132d8b-75e5-5726-bcc8-8fb82d4c2caa"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c210fac9-6d1b-5906-8549-925171650882"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("ca57fdc1-931f-5f96-ae4d-150c7833c471"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("ca5d3e31-fb2f-542c-9449-b06e002a0cb5"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d03947eb-6176-5ab2-b48e-a3738c885a1b"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, "смягч|ослаблени", "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("dfd7e422-8e87-5577-9542-9909afeaa9e1"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f0cc3dd3-08a4-5718-9fa3-65b6076c8f68"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f42eb083-5960-59be-b60e-0135fdffdbc4"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Weight" },
                values: new object[] { null, 0, null, "v1.2", 1.0m });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f6fe9315-0e7e-5c88-9872-550f14db36c8"),
                columns: new[] { "ContextStems", "ContextWindow", "ExcludePattern", "MethodVersion", "Pattern", "Weight" },
                values: new object[] { null, 0, null, "v1.2", "повышен[а-яё]*\\s+ответственност", 1.0m });

            migrationBuilder.InsertData(
                table: "TagRules",
                columns: new[] { "Id", "ContextStems", "ContextWindow", "CreatedAt", "CreatedBy", "DeletedAt", "Enabled", "ExcludePattern", "Field", "LastRunAt", "MethodVersion", "Pattern", "TagId", "UpdatedAt", "Weight" },
                values: new object[,]
                {
                    { new Guid("0152a1fc-759d-5008-aa3f-a1dde53a1c6a"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])депортац|выдворени|реадмисси", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("031ea446-956a-56d7-b721-1f1446183bf6"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])пошлин", new Guid("85c5d300-80d1-552c-8b90-ec437d80a507"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("03772acb-4a66-55ce-b8df-6ebd634059fa"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, "животноводств|сельскохозяйственн|продуктов\\s+животноводства", "Title", null, "v1.2", "(?<![а-яё])животн", new Guid("a4ffd605-21b9-5e53-97c8-05c2aa61d521"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("068f8b80-9b97-51c6-9a28-f525189784bc"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "выезд[а-яё]*\\s+из\\s+Российской|въезд[а-яё]*\\s+в\\s+Российскую", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("0c7dc2be-e7b9-5a14-802a-0c6e9a8f64c0"), new[] { "иностранн", "трудов" }, 4, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])патент", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("1d2cd0b1-3b54-537a-b300-2c293db2de0d"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "полномочи[а-яё]*\\s+между\\s+(?:органами|федеральными|региональными)", new Guid("dffc97e5-e351-53d0-85f5-7acd9a8ae383"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("24970f1a-f1e5-51c4-b81c-28d44d991471"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])грант", new Guid("6c222ac1-0a2e-522d-825e-8c8c6624dee5"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("4265b21e-ff1c-566b-a3ac-a8b3beb17b31"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])недр(?:а|ах|ам|ами|е|у)?(?![а-яё])", new Guid("a4ffd605-21b9-5e53-97c8-05c2aa61d521"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("4700bb9a-51fc-50db-9bbe-3e81a5d56fd0"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "специальн[а-яё]*\\s+военн[а-яё]*\\s+операци", new Guid("7e7a4719-e169-5889-ab39-bc263dc13e3f"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("47f9dfa0-da61-5562-b341-9f1c17a91a1a"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])отход[а-яё]*\\s+(?:производства|потребления)|обращени[а-яё]*\\s+с\\s+отходами|(?:размещени|захоронени|утилизаци)[а-яё]*\\s+отходов|загрязнени[а-яё]*[^.]{0,30}отходами", new Guid("a4ffd605-21b9-5e53-97c8-05c2aa61d521"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("4d364a82-91a8-5bab-8f39-cd71e7de8ac2"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "многоквартирн", new Guid("37e3d03d-b0e4-5e03-8f99-2aff71f7c41b"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("50b8a9ba-a91d-5264-87c3-24f2340b992c"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "прифронтов", new Guid("7e7a4719-e169-5889-ab39-bc263dc13e3f"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("511c8758-8b2c-5959-8bfe-3e6d23566693"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])миграц", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("53811c8c-cdac-52bf-af99-0140abc9ba9d"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "Запорожск|Херсонск", new Guid("7e7a4719-e169-5889-ab39-bc263dc13e3f"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("67e547a7-3069-5da1-81d9-6621a45b5264"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])ДНР|(?<![а-яё])ЛНР", new Guid("7e7a4719-e169-5889-ab39-bc263dc13e3f"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("691122ba-4e7d-5c84-9ed2-e13417837ed1"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "введени[а-яё]*\\s+(?:уголовн|административн)[а-яё]*\\s+ответственност", new Guid("c3c5b221-6654-5b9c-bcda-2f9ea4e88dcd"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("6abba814-1f1d-5e47-b39c-823efac0ee37"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, "оружи|охотничьего\\s+билета|дня\\s+охотника", "Title", null, "v1.2", "(?<![а-яё])охот", new Guid("a4ffd605-21b9-5e53-97c8-05c2aa61d521"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("6bbced8f-e243-5c0d-9ed5-80c5a4ca6c9d"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "государственн[а-яё]*\\s+поддержк", new Guid("6c222ac1-0a2e-522d-825e-8c8c6624dee5"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("6e8b4e16-4588-56cd-a95f-c931ce49a33c"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "перераспределени[а-яё]*\\s+полномочи", new Guid("dffc97e5-e351-53d0-85f5-7acd9a8ae383"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("709e9fac-5ecc-53bc-bad0-48c733d4148b"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "электронн[а-яё]*\\s+(?:услуг|закупк|торговл|подпис|документ|формат)", new Guid("d4769803-b17f-5b66-9056-9ca7c61387c5"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("80aedb81-adce-5968-a4a6-f555ed53f81d"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "изменени[а-яё]*\\s+климат|климатическ[а-яё]*\\s+(?:проект|политик|нейтральн|цел|регулирован)|парников", new Guid("a4ffd605-21b9-5e53-97c8-05c2aa61d521"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("857c01f3-e4d9-5f1e-9e84-2947d342dc0e"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "разграничени[а-яё]*\\s+полномочи", new Guid("dffc97e5-e351-53d0-85f5-7acd9a8ae383"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("94909456-c794-534f-9d5d-c1a38926d2af"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "разрешени[а-яё]*\\s+на\\s+(?:временное\\s+)?проживани|вид[а-яё]*\\s+на\\s+жительство", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("a2bb6361-f270-5c33-9f86-4bd910ed4b09"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "правов[а-яё]*\\s+положени[а-яё]*\\s+иностранн", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("c1fbb323-10b3-5ea5-86b5-6ae151191c9a"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])выброс", new Guid("a4ffd605-21b9-5e53-97c8-05c2aa61d521"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("c907ce68-2e2a-565e-940b-13fdccccc4ea"), new[] { "въезд", "выезд", "пребыван", "проживан", "труд", "учет", "патент", "депорт", "мигрант", "квот", "работ", "регистрац" }, 4, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "иностранн[а-яё]*\\s+граждан", new Guid("7d76a000-5d08-5be9-a925-080e1eb64ad2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("ca586af4-5094-56d1-9571-d71b4fee58aa"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "разрешени[а-яё]*\\s+на\\s+(?:строительств|ввод\\s+объект)", new Guid("f20f3702-b7b6-515f-b34a-ac399ddfaa29"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("d4b14bf8-f496-5cdc-b89b-95154dc32000"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "капитальн[а-яё]*\\s+ремонт", new Guid("37e3d03d-b0e4-5e03-8f99-2aff71f7c41b"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("e9977c8b-df33-5dbe-9485-09668e3e6969"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "(?<![а-яё])СВО(?![а-яё])", new Guid("7e7a4719-e169-5889-ab39-bc263dc13e3f"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new Guid("f8c3c6bc-456e-5d94-8953-782a1cbeb1b0"), null, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, true, null, "Title", null, "v1.2", "передач[а-яё]*\\s+(?:отдельных\\s+|части\\s+)?полномочи", new Guid("dffc97e5-e351-53d0-85f5-7acd9a8ae383"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("0152a1fc-759d-5008-aa3f-a1dde53a1c6a"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("031ea446-956a-56d7-b721-1f1446183bf6"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("03772acb-4a66-55ce-b8df-6ebd634059fa"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("068f8b80-9b97-51c6-9a28-f525189784bc"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("0c7dc2be-e7b9-5a14-802a-0c6e9a8f64c0"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("1d2cd0b1-3b54-537a-b300-2c293db2de0d"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("24970f1a-f1e5-51c4-b81c-28d44d991471"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("4265b21e-ff1c-566b-a3ac-a8b3beb17b31"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("4700bb9a-51fc-50db-9bbe-3e81a5d56fd0"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("47f9dfa0-da61-5562-b341-9f1c17a91a1a"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("4d364a82-91a8-5bab-8f39-cd71e7de8ac2"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("50b8a9ba-a91d-5264-87c3-24f2340b992c"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("511c8758-8b2c-5959-8bfe-3e6d23566693"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("53811c8c-cdac-52bf-af99-0140abc9ba9d"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("67e547a7-3069-5da1-81d9-6621a45b5264"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("691122ba-4e7d-5c84-9ed2-e13417837ed1"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("6abba814-1f1d-5e47-b39c-823efac0ee37"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("6bbced8f-e243-5c0d-9ed5-80c5a4ca6c9d"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("6e8b4e16-4588-56cd-a95f-c931ce49a33c"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("709e9fac-5ecc-53bc-bad0-48c733d4148b"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("80aedb81-adce-5968-a4a6-f555ed53f81d"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("857c01f3-e4d9-5f1e-9e84-2947d342dc0e"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("94909456-c794-534f-9d5d-c1a38926d2af"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("a2bb6361-f270-5c33-9f86-4bd910ed4b09"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c1fbb323-10b3-5ea5-86b5-6ae151191c9a"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c907ce68-2e2a-565e-940b-13fdccccc4ea"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("ca586af4-5094-56d1-9571-d71b4fee58aa"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d4b14bf8-f496-5cdc-b89b-95154dc32000"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("e9977c8b-df33-5dbe-9485-09668e3e6969"));

            migrationBuilder.DeleteData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f8c3c6bc-456e-5d94-8953-782a1cbeb1b0"));

            migrationBuilder.DropColumn(
                name: "ContextStems",
                table: "TagRules");

            migrationBuilder.DropColumn(
                name: "ContextWindow",
                table: "TagRules");

            migrationBuilder.DropColumn(
                name: "ExcludePattern",
                table: "TagRules");

            migrationBuilder.DropColumn(
                name: "Weight",
                table: "TagRules");

            migrationBuilder.DropColumn(
                name: "Confidence",
                table: "BillTags");

            migrationBuilder.DropColumn(
                name: "EvidenceCount",
                table: "BillTags");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("008e2760-709e-5843-96e0-2d31cdfd8ef1"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("0242862f-0a99-5a49-963b-c2f9b9356636"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("08faa142-7a4a-582e-9db4-8174833f6d01"),
                columns: new[] { "MethodVersion", "Pattern" },
                values: new object[] { "v1.1", "(?<![а-яё])отмен[а-яё]*\\s+ответственност" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("15e8f9a9-8435-51a9-8e80-21da71968107"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("2057911f-fecd-5b9a-80c3-0478e34060d0"),
                columns: new[] { "MethodVersion", "Pattern" },
                values: new object[] { "v1.1", "(?<![а-яё])аккредитац" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("21a3b6a5-e0f5-5a42-a177-db1afed62588"),
                columns: new[] { "MethodVersion", "Pattern" },
                values: new object[] { "v1.1", "(?<![а-яё])финансирован" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("21f530c7-b206-5888-ae6c-af75f0ea93db"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("2d070be8-f47e-5b6d-af7e-d3e2e4ec81d0"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("32655c61-f65c-50b1-aa10-ecb5dca3759f"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("32c62f31-fcff-568a-a52c-9eb04c0f5608"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("33249677-c996-5ad5-8d44-f84c05a9141d"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("39844144-cbcf-5d9c-8903-de48e895ae75"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("3b89daa2-f6c2-5950-a4c0-fd6d50fe00ba"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("40815f63-f84f-5deb-af29-c154b6fade5b"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("44291c29-99fb-5e62-a96b-09f7f2414e26"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("530993ad-9ab2-586f-a1de-ee1aa4f77a63"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("5352582b-a28f-551b-9cfd-cbb83d116c60"),
                columns: new[] { "MethodVersion", "Pattern" },
                values: new object[] { "v1.1", "(?<![а-яё])персональн[а-яё]*\\s+данн" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("5ac8e4d4-1928-5a9b-8ca8-15db25ef5d29"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("65e4097c-0ccf-5dfb-b025-86370c4fdd0e"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("690bb95d-656f-58c1-bba2-14f94f9c78de"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("77154775-2f80-59bc-8110-585b98aa38f6"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("7ed51734-8ede-5f1d-aa62-bf7fe487eaa1"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("815952ce-de2a-50e7-ae4a-fdfa2d42ddd3"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("89a6aad0-4421-57ce-97f3-254b4bb57b52"),
                columns: new[] { "MethodVersion", "Pattern" },
                values: new object[] { "v1.1", "(?<![а-яё])субсиди" });

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("9d7e2e84-12d8-5ad6-9953-14664cbf8641"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("a68622ec-5e04-56a2-981e-59cc6101c3d6"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("b07bd1a3-ab42-58e5-8fba-4d557f066af2"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("be132d8b-75e5-5726-bcc8-8fb82d4c2caa"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("c210fac9-6d1b-5906-8549-925171650882"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("ca57fdc1-931f-5f96-ae4d-150c7833c471"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("ca5d3e31-fb2f-542c-9449-b06e002a0cb5"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("d03947eb-6176-5ab2-b48e-a3738c885a1b"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("dfd7e422-8e87-5577-9542-9909afeaa9e1"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f0cc3dd3-08a4-5718-9fa3-65b6076c8f68"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f42eb083-5960-59be-b60e-0135fdffdbc4"),
                column: "MethodVersion",
                value: "v1.1");

            migrationBuilder.UpdateData(
                table: "TagRules",
                keyColumn: "Id",
                keyValue: new Guid("f6fe9315-0e7e-5c88-9872-550f14db36c8"),
                columns: new[] { "MethodVersion", "Pattern" },
                values: new object[] { "v1.1", "(?<![а-яё])повышен[а-яё]*\\s+ответственност" });
        }
    }
}