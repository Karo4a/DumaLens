using DumaLens.Api.Client;

namespace DumaLens.Web.Tests;

/// <summary>
/// Фикстуры данных Api для интеграционных тестов Web (репрезентативные значения)
/// </summary>
internal static class TestData
{
    public static StatsOverviewApiModel Overview()
    {
        return new StatsOverviewApiModel
        {
            TotalVotes = 102320,
            TotalDeputies = 1200,
            TotalFactions = 6,
            TotalBills = 20000,
            DateFrom = new DateTimeOffset(1994, 1, 11, 0, 0, 0, TimeSpan.Zero),
            DateTo = new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.Zero),
        };
    }

    public static ICollection<ConvocationApiModel> Convocations()
    {
        return new List<ConvocationApiModel>
        {
            new() { Number = 8, SiteCode = "8", Title = "VIII созыв", DateFrom = new DateTimeOffset(2021, 10, 12, 0, 0, 0, TimeSpan.Zero), DateTo = null, VoteCount = 17000 },
            new() { Number = 7, SiteCode = "7", Title = "VII созыв", DateFrom = new DateTimeOffset(2016, 10, 5, 0, 0, 0, TimeSpan.Zero), DateTo = new DateTimeOffset(2021, 10, 11, 0, 0, 0, TimeSpan.Zero), VoteCount = 20000 },
        };
    }

    public static ICollection<FactionApiModel> Factions()
    {
        return new List<FactionApiModel>
        {
            Faction("ER", "Единая Россия"),
            Faction("KPRF", "Коммунистическая партия Российской Федерации"),
            Faction("LDPR", "ЛДПР"),
            Faction("SR", "Справедливая Россия"),
            Faction("NL", "Новые люди"),
        };
    }

    public static FactionApiModel Faction(string code, string title)
    {
        return new FactionApiModel
        {
            Code = code,
            Title = title,
            Periods = new List<FactionPeriodApiModel>
            {
                new() { Convocation = 8, SiteId = 72100024, Title = title, DateFrom = new DateTimeOffset(2021, 10, 12, 0, 0, 0, TimeSpan.Zero), DateTo = null },
            },
            ConvocationStats = new List<FactionConvocationStatsApiModel>
            {
                new() { Convocation = 8, VoteCount = 17000, AvgAcceptPctMembers = 85.5, AvgDeclinePctMembers = 3.2, AvgAbstainPctMembers = 0.5, AvgNonePctMembers = 10.8 },
            },
        };
    }

    public static VoteFactionStatsApiModel FactionStat(string code, string title, int member, int accept, int decline, int abstain, int none)
    {
        var voted = accept + decline + abstain;
        return new VoteFactionStatsApiModel
        {
            FactionCode = code,
            FactionTitle = title,
            MemberCount = member,
            VotedCount = voted,
            AcceptCount = accept,
            DeclineCount = decline,
            AbstainCount = abstain,
            NoneCount = none,
            AcceptPctMembers = Pct(accept, member),
            DeclinePctMembers = Pct(decline, member),
            AbstainPctMembers = Pct(abstain, member),
            NonePctMembers = Pct(none, member),
            AcceptPctVoted = Pct(accept, voted),
            DeclinePctVoted = Pct(decline, voted),
            AbstainPctVoted = Pct(abstain, voted),
        };
    }

    public static ClassifierCatalogApiModel ClassifierCatalog()
    {
        return new ClassifierCatalogApiModel
        {
            LegalBranches = new List<ClassifierSectionApiModel>
            {
                new() { Code = "030.000.000", Title = "Гражданское право", Level = 1 },
                new() { Code = "030.030.000", Title = "Юридические лица", Level = 2, ParentCode = "030.000.000" },
                new() { Code = "090.000.000", Title = "Хозяйственная деятельность", Level = 1 },
            },
            ThematicBlocks = new List<ThematicBlockApiModel>
            {
                new() { Id = 62699, Name = "Экономическая политика" },
                new() { Id = 62702, Name = "Оборона и безопасность" },
            },
        };
    }

    public static VoteSearchResultApiModel SearchResultS2()
    {
        var item = new VoteApiModel
        {
            Id = 900001,
            Title = "О внесении изменений в КоАП РФ в части увеличения штрафов за нарушение правил дорожного движения",
            VotedAt = new DateTimeOffset(2024, 3, 12, 13, 40, 0, TimeSpan.FromHours(3)),
            Convocation = 8,
            BillNumber = "900001-8",
            Stage = VoteStage.SecondReadingRejectedAmendments,
            Outcome = VoteOutcome.Accepted,
            AcceptCount = 350,
            DeclineCount = 60,
            AbstainCount = 5,
            NoneCount = 35,
            HasResults = true,
            FactionStats = new List<VoteFactionStatsApiModel>
            {
                FactionStat("ER", "Единая Россия", 324, 295, 3, 0, 26),
                FactionStat("KPRF", "КПРФ", 57, 5, 36, 0, 16),
                FactionStat("NL", "Новые люди", 15, 12, 1, 0, 2),
            },
        };
        return new VoteSearchResultApiModel
        {
            TotalCount = 223,
            Page = 1,
            PageSize = 20,
            Items = new List<VoteApiModel> { item },
            BranchSummary = new List<VoteBranchSummaryApiModel>
            {
                new() { TopCode = "090", Title = "Хозяйственная деятельность", Count = 223 },
            },
        };
    }

    public static VoteDetailsApiModel VoteDetails126282()
    {
        return new VoteDetailsApiModel
        {
            Id = 126282,
            Title = "(третье чтение) О проекте федерального закона № 500091-8 «О внесении изменений в статью 29 Федерального закона „О государственном регулировании производства и оборота этилового спирта, алкогольной и спиртосодержащей продукции“»",
            VotedAt = new DateTimeOffset(2024, 3, 13, 15, 1, 13, TimeSpan.FromHours(3)),
            Convocation = 8,
            BillNumber = "500091-8",
            Stage = VoteStage.ThirdReading,
            Outcome = VoteOutcome.Accepted,
            AcceptCount = 396,
            DeclineCount = 0,
            AbstainCount = 0,
            NoneCount = 51,
            HasResults = true,
            Source = VoteSource.Archive,
            FactionStats = new List<VoteFactionStatsApiModel>
            {
                FactionStat("ER", "Единая Россия", 324, 289, 0, 0, 35),
                FactionStat("KPRF", "КПРФ", 57, 54, 0, 0, 3),
                FactionStat("NL", "Новые люди", 15, 12, 0, 0, 3),
            },
            DeputyVoteGroups = new List<DeputyVoteGroupApiModel>
            {
                new()
                {
                    FactionCode = "ER",
                    FactionTitle = "Единая Россия",
                    Deputies = new List<DeputyVoteApiModel>
                    {
                        new() { Id = 99113478, FullName = "Абакаров Хизри Магомедович", Result = VoteResult.Accept },
                        new() { Id = 99113479, FullName = "Аверов Дмитрий Львович", Result = VoteResult.None },
                    },
                },
            },
        };
    }

    public static BillApiModel Bill500091()
    {
        return new BillApiModel
        {
            Number = "500091-8",
            SozdUrl = "https://sozd.duma.gov.ru/bill/500091-8",
            Classification = new BillClassificationApiModel
            {
                LegalBranches = new List<BillLegalBranchApiModel>
                {
                    new() { Code = "090.000.000", TopCode = "090", RawLabel = "Хозяйственная деятельность" },
                },
                ThematicBlock = new BillThematicBlockApiModel { TopicId = 62699, TopicName = "Экономическая политика" },
                Form = "Федеральный закон",
                ResponsibleCommittee = "Комитет Государственной Думы по экономической политике",
                ProfileCommittee = "Комитет Государственной Думы по экономической политике",
                Source = "СОЗД",
                ImportedAt = new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero),
            },
            Votes = new List<BillVoteApiModel>
            {
                new()
                {
                    Id = 126282,
                    VotedAt = new DateTimeOffset(2024, 3, 13, 15, 1, 13, TimeSpan.FromHours(3)),
                    Stage = VoteStage.ThirdReading,
                    Outcome = VoteOutcome.Accepted,
                    FactionPositions = new List<BillFactionPositionApiModel>
                    {
                        new() { FactionCode = "ER", FactionTitle = "Единая Россия", AcceptPctMembers = 89.2, DeclinePctMembers = 0, AbstainPctMembers = 0, NonePctMembers = 10.8 },
                    },
                },
            },
        };
    }

    public static DeputyApiModel Deputy()
    {
        return new DeputyApiModel
        {
            Id = 99113478,
            FullName = "Абакаров Хизри Магомедович",
            SortName = "Абакаров Хизри Магомедович",
            TotalVotes = 17000,
            AcceptCount = 15000,
            DeclineCount = 200,
            AbstainCount = 50,
            NoneCount = 1750,
            ParticipationPct = 89.7,
            Factions = new List<DeputyMembershipApiModel>
            {
                new() { Convocation = 8, FactionCode = "ER", FactionTitle = "Единая Россия", PeriodTitle = "Единая Россия", DateFrom = new DateTimeOffset(2021, 10, 12, 0, 0, 0, TimeSpan.Zero), DateTo = null },
            },
        };
    }

    public static ICollection<DeputyListItemApiModel> DeputyList()
    {
        return new List<DeputyListItemApiModel>
        {
            new() { Id = 99113478, FullName = "Абакаров Хизри Магомедович", SortName = "Абакаров Хизри Магомедович", FactionCodes = new List<string> { "ER" } },
        };
    }

    /// <summary>
    /// Публичный справочник тегов: два аспекта, один экспериментальный тег, счётчики
    /// </summary>
    public static ICollection<TagApiModel> TagList()
    {
        return new List<TagApiModel>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Slug = "fines",
                Title = "Штрафы",
                Aspect = "instrument",
                Description = "Вводит, меняет или отменяет штрафы",
                Status = "active",
                BillCount = 12,
                VoteCount = 20,
                PendingCount = 2,
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Slug = "migration",
                Title = "Миграция",
                Aspect = "subject",
                Description = "Миграционный учёт",
                Status = "active",
                IsExperimental = true,
                BillCount = 0,
                VoteCount = 1,
            },
        };
    }

    /// <summary>
    /// Страница модерации: справочник и одна pending-привязка из очереди
    /// </summary>
    public static TagModerationPageApiModel ModerationPage()
    {
        return new TagModerationPageApiModel
        {
            Tags = TagList().ToList(),
            Queue = new List<TagQueueItemApiModel>
            {
                new()
                {
                    EntityId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    EntityType = "bill",
                    EntityKey = "500091-8",
                    EntityTitle = "500091-8",
                    TagId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    TagSlug = "fines",
                    TagTitle = "Штрафы",
                    Source = "auto_keyword",
                    Justification = "Правило «штраф»",
                    Confidence = 0.85,
                    EvidenceCount = 2,
                    CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                },
            },
            QueueTotalCount = 1,
        };
    }

    /// <summary>
    /// Экран качества: карантин, голосование без стадии и применённое исправление
    /// </summary>
    public static QualityPageApiModel QualityPage()
    {
        return new QualityPageApiModel
        {
            Quarantine = new List<QuarantineItemApiModel>
            {
                new() { Id = Guid.NewGuid(), SiteId = 777, Reason = "Заголовок пуст", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) },
            },
            StageUnknownVotes = new List<QualityVoteApiModel>
            {
                new() { SiteId = 778, Title = "О проекте постановления", Stage = "Unknown", StageRaw = "???" },
            },
            Corrections = new List<CorrectionApiModel>
            {
                new()
                {
                    Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                    EntityType = "vote",
                    EntityId = "778",
                    Field = "stage",
                    OldValue = "Unknown",
                    NewValue = "FirstReading",
                    Reason = "Нормализация стадии",
                    Status = "applied",
                    CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                },
            },
        };
    }

    /// <summary>
    /// Журнал аудита: одна запись слияния со снимками до и после
    /// </summary>
    public static AuditPageApiModel AuditPage()
    {
        return new AuditPageApiModel
        {
            TotalCount = 1,
            Items = new List<AuditItemApiModel>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    UserName = "moderator",
                    Role = "Moderator",
                    Action = "tag.merge",
                    EntityType = "tag",
                    EntityId = "11111111-1111-1111-1111-111111111111",
                    BeforeJson = "{\"status\":\"active\"}",
                    AfterJson = "{\"status\":\"merged\"}",
                    Reason = "Дубликат",
                    CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                },
            },
        };
    }

    /// <summary>
    /// Карточка законопроекта с утверждёнными тегами
    /// </summary>
    public static BillApiModel BillWithTags()
    {
        return new BillApiModel
        {
            Number = "500091-8",
            SozdUrl = "https://sozd.duma.gov.ru/bill/500091-8",
            Votes = new List<BillVoteApiModel>(),
            Tags = TagList().ToList(),
        };
    }

    private static double? Pct(int count, int total)
    {
        return total > 0 ? Math.Round((double)count / total * 100, 2) : null;
    }
}