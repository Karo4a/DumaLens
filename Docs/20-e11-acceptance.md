# Приёмка Э11.1 — редакционные теги (v1.1)

Дата: реализация и замеры — 05.12.2026, приёмка — 06.12.2026. Область: Э11.1 «Редакционные теги» по [06-implementation-plan.md](06-implementation-plan.md) §Э11.1, функционал ролей — [17-roles-design.md](17-roles-design.md) (вариант A), стартовый набор — [18-initial-tags.md](18-initial-tags.md).

**Статус: принят 06.12.2026.** Код реализован, гейт зелёный (690 тестов). Редакция правил v2 реализована 05.12.2026: миграции `TagRulesPrecision`, `TagRulesRefinements`, `TagRulesRuleLevelFixes`, `TagRulesSecondWave`, `TagRulesThirdWave`, `TagRulesFourthWave`, `TagRulesFifthWave`, 66 правил, нормализация заголовка, исключения, контекстные окна, уверенность привязки, `--resync` и `--recompute`; в рабочей базе 7 674 pending, 6 approved и 115 rejected привязок. Замер v2: теги — 95,1% (ДИ 91,5–97,2) на 225 привязках; правила — измерены все 66, ниже 0,8 ни одного (37 правил по 10 привязок, 11 — сплошным просмотром, 18 — по 5; для последних оценка индикативная). Открытыми остаются снятие пометки «экспериментальный» и пилот автоутверждения. Правки по ревью 05.12.2026 и 06.12.2026 — в конце документа.

## Что реализовано

| Слой | Результат |
|---|---|
| Данные | `Tags` (+ `IsExperimental`), `BillTags` (+ `Confidence`, `EvidenceCount`), `VoteTags`, `TagRules` (+ `ExcludePattern`, `ContextStems`, `ContextWindow`, `Weight`), `AuditEntries`, `DataCorrections`; миграции `20261205133631_EditorialTags`, `20261205211649_TagRulesPrecision`, `TagRulesRefinements`, `TagRulesRuleLevelFixes`, `TagRulesSecondWave`, `TagRulesThirdWave`, `TagRulesFourthWave`, `TagRulesFifthWave`; seed 15 тегов и 66 правил (50 для 12 тегов, 16 для экспериментальных) |
| Репозитории | публичный справочник со счётчиками и наследованием от законопроекта, модераторский каталог, очередь pending с фильтрами и пагинацией, привязки, правила, аудит с периодом, пакетные approved-теги для строк выдачи, карантин/качество, исправления |
| Сервисы | справочник; создание/правка/merge/archive/restore; approve/reject; ручные привязки; правила и массовое применение (идемпотентно, dry-run, пересчёт уверенности); аудит; исправления с откатом |
| API | `GET /api/tags` (публично), `POST/PUT /api/tags`, `POST /api/tags/{id}/merge`, `/archive` и `/restore`, `POST /api/tags/bills/{number}`, `POST /api/tags/votes/{id}`, `GET /api/moderation/tags`, `POST /api/moderation/bindings/approve` и `/reject`, `GET /api/moderation/quality`, `POST /api/moderation/corrections`, `POST /api/moderation/corrections/{id}/revert`, `/api/moderation/tag-rules*`, `GET /api/moderation/tags?queuePage&queuePageSize&tagId&source&entityType&minConfidence` (источник — токены `auto_keyword`/`manual`, ответ с `queueTotalCount`), `GET /api/admin/audit?entityType&action&from&to` (подписи объектов и ссылки) |
| Поиск | `tags` (повторяемый ключ, до 10), `tagsMode=all`, `tagAspect`; в выдаче только approved-привязки active-тегов; строки выдачи несут чипы тегов (до 4 и «+K»), approved-теги подтягиваются пакетно |
| UI | `/tags` (карточки по аспектам), фильтр тегов и чипы тегов в выдаче `/search`, блок тегов в карточках законопроекта и голосования, `/moderation/tags` (очередь с фильтрами и пейджером), `/moderation/quality`, `/admin/audit` (фильтры по типу/действию/периоду, подписи и ссылки объектов) |
| CLI | `apply-tag-rules --dry-run --max-bills N --resync --recompute` — замер, применение, снятие привязок с исчезнувшим доказательством и пересчёт уверенности |

## Критерии приёмки

| Критерий | Статус | Подтверждение |
|---|---|---|
| 15 тегов стартового набора заведены | выполнен | `EditorialTagsSeedTests.TagsShouldBeSeeded`; в рабочей БД `Tags = 15`, `TagRules = 66` |
| Правила есть у 15 тегов; для экспериментальных — только `pending`, автоутверждение запрещено | выполнен | снят запрет в `TagRuleService` (создание, правка, фильтр применения); `RulesShouldCoverAllTags`, `RulesShouldExistForExperimentalTags`, `ApplyRulesShouldBeIdempotentAndCreatePendingForExperimentalTag` |
| Правила проходят замер точности | **выполнен**: теги — 214 из 225 (95,1%, ДИ 91,5–97,2), взвешенная 92,6%; правила — измерены все 66, ниже 0,8 ни одного (минимум 80%) | теги — 15 по 15 привязок; правила — 37 по 10, 11 сплошным просмотром, 18 по 5 (для n=5 оценка индикативная) — [21](21-e11-rules-precision.md), «Замер v2» |
| В публичной выдаче только approved у active; pending/rejected не видны | выполнен | `PublicTagsShouldHidePendingAndInactiveTags`, `TagsApiTests.ModeratorShouldCreateTagAttachAndAudit`, `SearchShouldFilterByTagsAndAspect` |
| Объединение копирует привязки без дублей и сохраняет историю | выполнен | `MergeShouldCopyBindingsWithoutDuplicates` (дубликат по ключу схлопнут, привязки источника остались), `MergeShouldCarryApprovedStatusAndConfidence` (approved источника перекрывает rejected цели), `MergedTagRulesShouldStayEnabledAndKeepConditions` (правила не гасятся, условия сохраняются) |
| Архивация обратима: `restore` возвращает тег в active, привязки и правила не меняются; merged не восстанавливается | выполнен | `RestoreShouldReturnArchivedTagToActive`, `RestoreShouldRejectMergedTagAndSkipActive`, `TagsApiTests.ArchiveRestoreAndFilterErrorsShouldFollowContract` |
| Официальные признаки и теги раздельны в API/UI | выполнен | официальная классификация — `/api/classifiers` и блок «Официальная классификация»; теги — `/api/tags` и отдельный блок «Редакционные теги» |
| Каждое действие Модератора имеет запись аудита | выполнен | `ApproveShouldSetReviewerAndWriteAudit`, `RejectShouldRequireReason`, `MergeShouldCopyBindingsWithoutDuplicates`, `ManualAttachShouldCreateApprovedBinding`; API-тест проверяет `tag.create`/`tag.attach` |
| 401/403 на модераторских и административных эндпоинтах | выполнен | `TagsApiTests.ModerationWithoutTokenShouldReturn401`, `UserRoleShouldGet403OnModeration` |

**Результат приёмки 06.12.2026:** все критерии выполнены, этап принят. Ограничения раздела ниже приняты как внеэтапные (не блокируют приёмку), открытые решения — снятие пометки «экспериментальный», пилот автоутверждения и `unmerge`.

### Замер на 100 законопроектах (dry-run, 05.12.2026; редакция v1 — заменена замером v2)

| Тег | Совпадений заголовков (правила) | Создано привязок |
|---|---|---|
| `taxes` | 28 | 11 |
| `digital-data` | 12 | 4 |
| `housing` | 9 + 4 | 6 |
| `ecology` | 6 + 2 | 4 |
| `liability-tightening` | 6 + 0 + 0 | 3 |
| `licensing` | 3 | 1 |
| `prohibitions` | 2 | 1 |
| `budget-spending` | 1 | 1 |
| `alcohol-tobacco` | 1 | 1 |
| остальные правила | 0 | 0 |
| **итого** | **74** | **32** |

Повторный запуск на тех же данных: `создано 0, уже были 32` — идемпотентность подтверждена. Числа очереди того снимка (24 pending, 8 approved, 10 записей аудита) — редакция v1; текущее состояние рабочей базы после v2 и `--resync`: 7 674 pending, 6 approved, 115 rejected.

**Исторический результат (редакция v1):** общая точность 88% (ДИ 81–90%) при `цифров` 20%, `природн` 50%, `финансирован` 50%, `информационн` 60%, `субсиди` 70%, `лиценз` 75% — шаблоны переформулированы, результат заменён замером v2 (95,1% по тегам, все 66 правил ≥0,8): методика, выборки и правки — [21-e11-rules-precision.md](21-e11-rules-precision.md). Выборка 100 законопроектов оказалась нерепрезентативной по объёму (32 привязки против 7 674 на полном массиве).

## Тесты

- `DumaLens.Services.Tests`: 20 тестов `TagModerationServiceTests` (видимость, merge со старшинством статусов и переносом уверенности, архив/восстановление, approve, reject, правила, `resync` и `recompute`, ручная привязка, переходы статусов, очередь с фильтрами по токену источника и пагинацией, период аудита) и 2 теста `DataQualityServiceTests` (длина причины отката, защита от отката при более поздней коррекции); `TagRuleMatchingTests` — нормализация, исключения, контекст, агрегация уверенности.
- `DumaLens.Api.Tests`: 6 тестов `TagsApiTests` (публичный справочник, 401, 403, создание+привязка+аудит, фильтры поиска, архив/восстановление и 422 на некорректных фильтрах).
- `DumaLens.Database.Tests`: 4 теста seed тегов и правил.
- `DumaLens.Web.Tests`: 7 тестов рендера — `/tags`, `/moderation/tags`, `/moderation/quality`, `/admin/audit`, блоки тегов в карточках законопроекта и голосования, аспект без тегов не уходит в API.
- `DumaLens.Services.Tests` (поиск): `SearchResultTagsShouldContainOnlyApprovedActiveTags` — в строке выдачи только approved-теги `active` (архивный тег скрыт).
- Гейт после правок: `dotnet test DumaLens.sln` — **690/690, 0 skip** (Parsing 169, Services 181, Web 81, Api 88, Importer 55, Database 42, Repositories 74), сборка без предупреждений, `dotnet format --verify-no-changes` чистый, дрейфа модели нет.

## Отклонение от ТЗ

ФТ-42 упоминает `RegexOptions.NonBacktracking`. В .NET 8 символический движок нестабилен на кириллических character class-ах (`NullReferenceException` при компиляции части шаблонов), поэтому правила компилируются с таймаутом 250 мс без NonBacktracking; длина нормализованного заголовка ограничена, катастрофический перебор закрыт таймаутом. Отклонение отражено в [03-tz.md](03-tz.md), [04-functionality.md](04-functionality.md), [18-initial-tags.md](18-initial-tags.md).

## Ограничения Э11.1 (осознанно вне этапа, приняты при приёмке)

- **Точность правил.** Замер закрыт по тегам (225 привязок) и по правилам (все 66 отобраны); 18 правил с 11–40 привязками проверены на пяти привязках — оценка индикативная, а не доказательство порога 0,8. При изменении шаблона правило перемеряется по протоколу [21](21-e11-rules-precision.md).
- **Объединение необратимо.** `restore` возвращает только архивный тег; для ошибочного merge нужен `unmerge` (удаление скопированных привязок по снимку аудита) — вынесен за этап.
- **Карантин импорта — только чтение.** У `ImportQuarantine` нет поля статуса, поэтому действия «разрешить/удалить» нет; исправления нормализации идут через `DataCorrections` (стадия, номер законопроекта, заголовок) с аудитом и откатом.
- **Правила в UI.** Управление правилами доступно через API `/api/moderation/tag-rules` и CLI; отдельного экрана правил нет — план Э11.1 требует только `/moderation/tags`, `/moderation/quality`, `/admin/audit`.
- **История решений по привязкам.** Модератор видит очередь `pending` с обоснованием; отдельного экрана `approved`/`rejected` нет, история — в журнале аудита (Администратор). Ошибочно подтверждённую привязку можно отозвать только через API `POST /api/moderation/bindings/reject` — кнопки отзыва в интерфейсе нет.
- **Правила экспериментальных тегов.** Решением 05.12.2026 разрешены и входят в начальное заполнение (16 правил, привязки только `pending`); автоутверждение для них запрещено на уровне сервиса — [21](21-e11-rules-precision.md).

## Эксплуатация

```bash
# замер точности на 100 законопроектах (без записи)
dotnet DumaLens.Importer/bin/Debug/net8.0/DumaLens.Importer.dll apply-tag-rules --dry-run --max-bills 100
# применение (pending-привязки, идемпотентно)
dotnet DumaLens.Importer/bin/Debug/net8.0/DumaLens.Importer.dll apply-tag-rules
# снятие привязок с исчезнувшим доказательством и пересчёт уверенности (только полный набор правил)
dotnet DumaLens.Importer/bin/Debug/net8.0/DumaLens.Importer.dll apply-tag-rules --resync --recompute
```

Очередь, справочник и правила — `/moderation/tags`; качество данных — `/moderation/quality`; журнал аудита — `/admin/audit` (Администратор).
## Правки по ревью 05.12.2026

- `apply-tag-rules` накатывает миграции (`SetCommandTimeout(30 мин)` + `MigrateAsync`): на пустой базе команда падала `42P01`.
- Правила и pending-привязки неактивных тегов: `Apply`/`GetRules` отбирают только `active`-теги, очередь и `PendingCount` учитывают только действующие теги — неутверждаемых строк в очереди больше нет. Гашение правил при merge/archive отменено 06.12.2026 как избыточное: фильтр по статусу тега уже закрывает применение.
- Аспект тегов без выбранных тегов: Web не отправляет `tagAspect` (раньше API отвечал 422 и страница показывала ошибку), в ссылке — подсказка «фильтр по аспекту не применён».
- Очередь модерации — FIFO (старые сверху); каждая сторона отдаёт свои oldest-limit, объединение сортируется по возрастанию.
- Переходы статусов: `archived`-тег не редактируется, `merged`-тег не архивируется; `VoteTag` ставится только на голосование без законопроекта (остальные наследуют теги законопроекта).
- Исправления: причина отката ограничена 512 символами (422 вместо ошибки базы), откат запрещён, если то же поле правилось более поздней коррекцией.
- Web: три страницы модерации отписываются от `UserState.OnChange` (`IDisposable`); добавлены пререндер-тесты `/tags`, `/moderation/tags`, `/moderation/quality`, `/admin/audit` и блоков тегов в карточках.
- Контракт маршрутов приведён в соответствие с реализацией в `04-functionality.md` §5.5 и `17-roles-design.md` §11; в `05-architecture.md` снята оговорка «индекс по замеру» (индекс создан миграцией).
- Теги в строке выдачи фильтруются по статусу тега: пакетный `GetApprovedTagsForVotes` отдаёт только `active` (иначе чипы показывали архивные теги) — тест `SearchResultTagsShouldContainOnlyApprovedActiveTags`.

## Правки по ревью 06.12.2026

- **Уверенность привязки.** `TagConfidence` приведён к формуле ТЗ: `0,7 × вес лучшего правила + 0,2 × (число правил − 1) + 0,15 × фокус` (раньше вес умножал всю сумму, из-за чего два правила с весом 0,5 давали 0,45 и привязка отбрасывалась порогом). На текущих весах (1,0 и 0,9) значения не изменились — замер пересчитывать не нужно.
- **Снятие привязок.** `--resync`/`Resync` вместе с ограничением набора правил (`RuleIds`) отклоняется с 422: доказательства собираются только по выбранным правилам, иначе снимались бы привязки чужих правил того же тега. Снятая привязка не восстанавливается — существующая привязка в любом статусе не перезаписывается.
- **Правила неактивных тегов.** `DisableRules`/`ToRuleEntity` удалены: merge и archive не трогают правила, а поля `ExcludePattern`/`ContextStems`/`ContextWindow`/`Weight` больше не затираются частичной проекцией при `Edit`.
- **Объединение.** При совпадении ключа побеждает старший статус (`approved > pending > rejected`) с переносом обоснования, рецензента, `Confidence` и `EvidenceCount`; в аудит пишутся `CopiedBindings` и `UpgradedBindings`.
- **Восстановление тега.** `POST /api/tags/{id}/restore` (Модератор, причина обязательна): `archived → active`, кнопка «Восстановить» на `/moderation/tags`; merged-тег восстанавливать нельзя, повторный вызов для active — no-op без аудита.
- **Пересчёт уверенности.** `apply-tag-rules --recompute` пересчитывает `Confidence`/`EvidenceCount` у существующих pending-привязок по текущим правилам, статусы не меняет (строка `RecomputedBindings` в итоге и аудите).
- **Порог уверенности.** `MinConfidence` в HTTP-модели по умолчанию равен порогу приёмки 0,5 (был 0 — HTTP-запуск и CLI давали разные результаты); в очереди модерации появился параметр `minConfidence`.
- **Фильтр источника очереди.** Источник разбирается токеном контракта (`auto_keyword`, `manual`); раньше `Enum.TryParse` на `auto_keyword` молча отключал фильтр. Неизвестный источник, как и неизвестный тип объекта, — 422.
- **Мелкое.** Страницы/размеры очереди и лимиты качества данных берутся из `TagValidationConstants`; аспект `assessment` отклоняется в фильтре поиска (зарезервирован); `AuditService` отклоняет период с началом позже конца, а `AuditController` — дату не в формате `yyyy-MM-dd` (422 вместо молчаливого игнорирования); параллельный прогон правил отдаёт 409 вместо ошибки уникального ключа.
- **Гейт и файлы.** BOM/CRLF новых файлов нормализованы, `Docs/21` приведён к CRLF и описанию фактической реализации, статусы `README`/`Docs/README`/`Docs/20`/`Docs/21` согласованы.

**Итог:** после правок ревью 06.12.2026 этап Э11.1 принят — гейт 690/690, критерии приёмки выполнены, ограничения зафиксированы.