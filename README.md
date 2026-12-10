# DumaLens

Поисковая система и аналитика голосований Государственной Думы РФ: **102 320 голосований за 1994–2024 годы** (~45,6 млн индивидуальных голосов депутатов) из открытого архива (до 13.03.2024) + пополнение **до наших дней** с живого сайта [vote.duma.gov.ru](http://vote.duma.gov.ru), включая IX созыв (с 30.09.2026).

Ключевая возможность — поиск голосований по **позициям фракций** с настраиваемыми порогами и базой расчёта процента: например, «Новые люди — ЗА ≥ 70 % от состава, КПРФ — ПРОТИВ ≥ 50 % от проголосовавших». Плюс полнотекстовый поиск по заголовкам, фильтры (созыв, даты, номер законопроекта, стадия, итог) и карточки голосований, законопроектов, фракций и депутатов.

Проект независимый и исследовательский: не связан с Государственной Думой, СОЗД (`sozd.duma.gov.ru`) и api.duma.gov.ru; использует только публичные данные.

## Статус

MVP завершён (этапы Э0–Э10); Э11.0 реализован, Э11.1 и Э12 приняты 06.12.2026. Гейт на приёмке Э12 — 706 тестов; текущий прогон — **747 тестов, 0 пропусков**.

| Этап | Статус | Итог | Отчёт |
|---|---|---|---|
| Э0–Э10 | принят | каркас, импорт архива, поиск, API и карточки, интерфейс, вход и роли, производительность, развёртывание | [16](Docs/16-e10-acceptance.md) |
| Э11.0 | реализован | официальные признаки СОЗД, импорт 24 012 карточек из 24 015 | [19](Docs/19-e11-collection-perf.md) |
| Э11.1 | принят 06.12.2026 | редакционные теги: 15 тегов (3 экспериментальных), 66 правил, точность 95,1 % (ДИ 91,5–97,2) | [20](Docs/20-e11-acceptance.md), [21](Docs/21-e11-rules-precision.md) |
| Э12 | принят 06.12.2026 | экспертная важность 0–10, сохранённые запросы, коллекции, экспорт CSV/JSON | [22](Docs/22-e12-acceptance.md) |

Остаток и ограничения — в отчётах приёмки: `unmerge`, снятие пометки «экспериментальный», пилот автоутверждения; robots.txt СОЗД запрещает обход — запуск только с `--allow-disallowed-robots` при разрешении оператора источника.

План этапов, архитектурные решения (ADR) и отчёты приёмки — в [Docs/](Docs/README.md).

## Стек

- **.NET 8 / C# 12**, два независимых хоста: `DumaLens.Api` (ASP.NET Core REST) и `DumaLens.Web` (Blazor Server); Web обращается к Api только по HTTP через NSwag-клиент `DumaLens.Api.Client`
- **PostgreSQL 16+** + EF Core 8 (Npgsql); полнотекстовый поиск средствами PostgreSQL (русская конфигурация, префиксные лексемы)
- AngleSharp (парсинг HTML), System.CommandLine (CLI импортёра), AutoMapper, FluentValidation
- xUnit + FluentAssertions + Moq; интеграционные тесты на одноразовых PostgreSQL-базах

## Требования

- .NET 8 SDK (`global.json` пинит 8.0.x)
- Visual Studio 2022 **17.8+** — только для работы в IDE (консольная сборка и скрипты `Deploy/` от версии VS не зависят; подробности — [Docs/08-deployment.md](Docs/08-deployment.md))
- PostgreSQL 16+ (проверено на 17), учётная запись с правами создания баз
- Windows или Linux; скрипты `Deploy/` — Windows (cmd), CLI импортёра кроссплатформенный
- Для развёртывания на сервере через Docker — только Docker 24+ с compose v2; SDK и PostgreSQL
  нужны на машине разработки (см. «Вариант с Docker» ниже)

## Данные

Исторический архив — открытые данные репозитория [data-dumaGovRu/vote](https://github.com/data-dumaGovRu/vote) (коммит `b9f6118` от 16.03.2024):

1. Скачать ZIP-архив репозитория: <https://github.com/data-dumaGovRu/vote/archive/refs/heads/master.zip> (~851 МБ; внутри — `vote-master/poll/*.json`).
2. Сохранить как `vote-master.zip` в корень репозитория (файл исключён из git).

Живой сайт `vote.duma.gov.ru` пополняет базу кроулером: листинги созывов I–IX, карточки новых голосований, добор итогов и процента «За» у архивных. Архив обрывается 13.03.2024 и имеет пробелы в концах VI и VII созывов — кроулер закрывает эти пробелы и доводит базу до наших дней; сайт обновляется ежедневно, периодические запуски поддерживают данные актуальными. Кроулер читает `robots.txt` и соблюдает паузы вежливости. Паспорт архива с контрольными суммами — [Docs/02-data-sources.md](Docs/02-data-sources.md).

## Быстрый старт

```bash
git clone https://github.com/Karo4a/DumaLens.git
cd DumaLens
dotnet restore
```

Строка подключения задаётся переменной окружения (в `appsettings.json` — только плейсхолдер `CHANGE_ME`):

```bat
:: Windows (cmd)
set ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=dumalens;Username=postgres;Password=***
```

```bash
# Linux / macOS
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=dumalens;Username=postgres;Password=***"
```

Импорт архива (база `dumalens` создаётся и мигрируется автоматически, psql/dotnet-ef не нужны):

```bat
:: Windows — инкрементальная сборка → импорт --bulk → сверка с паспортом
Deploy\import.cmd
```

```bash
# Кроссплатформенно
dotnet run --project DumaLens.Importer -c Release -- import-archive --zip vote-master.zip --bulk
dotnet run --project DumaLens.Importer -c Release -- verify
```

Полный импорт занимает ~6 минут на эталонной машине (8 ядер, 32 ГБ, SATA SSD); `verify` сверяет 24 контрольные суммы с паспортом архива. Bulk-режим требует владения таблицами и пустых потоковых таблиц; при нехватке прав автоматически включается обычный режим.

Запуск хостов:

```bash
dotnet run --project DumaLens.Api    # http://localhost:5200/swagger
dotnet run --project DumaLens.Web    # http://localhost:5100 (Blazor-интерфейс)
```

Windows-демо одним скриптом: `Deploy\demo.cmd` (сборка, запуск Api и Web, браузер открывается сам). Пополнение с живого сайта:

```bash
dotnet run --project DumaLens.Importer -c Release -- crawl --convocation 0 --parallel 8 --delay-ms 500
```

`--convocation 0` — все созывы I–IX. Замеренная рабочая точка: `--parallel 8 --delay-ms 0` (сайт выдерживает и 16 потоков); значения по умолчанию консервативны (`--parallel 1 --delay-ms 1000`). Если HTTPS сайта недоступен в вашей сети, добавьте `--base-url http://vote.duma.gov.ru`. Остановка безопасна в любой момент; повторный запуск добирает недостающее без дубликатов.

### Вариант с Docker (сервер)

Описанное выше — локальный запуск: нужны .NET SDK и PostgreSQL. Для публичного сервера в репозитории
есть готовый однохостовый стек `Deploy/docker/`: PostgreSQL, Api, Web, nginx (TLS, CSP, лимиты частоты)
и certbot, один образ на три хоста. Рассчитан на 1 vCPU / 2 ГБ; подробности, приёмка и бэкапы —
[Deploy/docker/README.md](Deploy/docker/README.md).

```bash
cp Deploy/docker/.env.example Deploy/docker/.env      # DOMAIN, DB_PASSWORD, JWT_SIGNING_KEY
docker compose -f Deploy/docker/docker-compose.yml build
# сертификат выпускается до первого запуска (шаг 4 в README стека), затем:
docker compose -f Deploy/docker/docker-compose.yml up -d
```

Api и PostgreSQL наружу не публикуются: единственная точка входа — nginx. Обновление приложения —
пересборка образа и `up -d`; файлы внутри контейнера на сервере не правят.

## CLI импортёра

Глобальный флаг `--connection` — строка подключения (по умолчанию берётся из `ConnectionStrings__DefaultConnection`).

| Команда | Назначение | Ключевые флаги |
|---|---|---|
| `import-archive` | Потоковый импорт `vote-master.zip` (без распаковки) | `--zip`, `--bulk`, `--resume`, `--batch N` (500), `--workers N` (ядра−2), `--max-files N`, `--log` |
| `verify` | Сверка контрольных сумм базы с паспортом архива | `--report` |
| `crawl` | Обход живого сайта: листинги, добор итогов, новые карточки | `--convocation N` (0 — все), `--from-page N`, `--delay-ms N` (1000), `--parallel N` (1), `--batch N` (100), `--max-cards N`, `--base-url`, `--log` |
| `recalc-stats` | Полный пересчёт фракционных агрегатов из индивидуальных голосов (ремонтный инструмент) | — |
| `normalize-titles` | Очистка ведущих служебных маркеров «*»/«**» в заголовках голосований (идемпотентно) | — |
| `normalize-branches` | Код отрасли для строк без кода: точное совпадение названия с разделом справочника (идемпотентно) | `--dry-run` |
| `import-sozd` | Официальные признаки карточек СОЗД: отрасли законодательства, тематический блок, форма, комитеты, примерная программа (robots.txt соблюдается) | `--number a,b`, `--resume`, `--delay-ms N` (500), `--workers N` (1; 0 — авто ≤4), `--max-cards N`, `--base-url`, `--log`, `--allow-disallowed-robots` |
| `migrate` | Применить миграции EF к существующей базе без импорта данных (обновление схемы при выкатке) | — |
| `restore-schema` | Довосстановление индексов/FK после аварийного bulk-импорта без реимпорта | — |
| `create-admin` | Создать администратора (временный пароль, смена обязательна при первом входе) | `--login`, `--name`, `--email`, `--password` (по умолчанию генерируется) |

## API

Swagger UI: `http://localhost:5200/swagger` (среда Development). Эндпоинты: поиск и карточка голосования (`GET /api/votes`, `GET /api/votes/{id}`), законопроекты, фракции, депутаты, созывы, сводная статистика, справочники официальных признаков (`GET /api/classifiers`); аутентификация (`POST /api/auth/login|refresh|logout|change-password`, `GET /api/auth/me`) и управление пользователями для Администратора (`/api/users`). Enum-значения передаются строковыми токенами; ошибки валидации — 422. Публичное чтение данных голосований доступно без токена.

Пример поиска (проверено на полном архиве: 530 совпадений, включая все чтения законопроекта 500091-8):

```
GET /api/votes?q=алкоголь&pageSize=20
```

Фракционные условия, фильтры и сортировки — в Swagger и [Docs/04-functionality.md](Docs/04-functionality.md). Производительность на полном массиве (архив + сайт, замеры Э10): p95 поиска 345 мс последовательно и 864 мс под нагрузкой 8 воркеров (норматив < 1 с), карточки голосования ~6 мс (норматив < 300 мс) — [отчёт о производительности](Docs/15-e10-performance.md).

NSwag-клиент `DumaLens.Api.Client` генерируется из спеки запущенного Api (`http://localhost:5200/swagger/v1/swagger.json`): `dotnet tool restore`, затем из каталога `DumaLens.Api.Client` — `dotnet nswag run ClientOptions.nswag`.

## Тесты

```bash
dotnet test DumaLens.sln
```

Интеграционные тесты создают одноразовые PostgreSQL-базы (шаблон `dumalens_{0}`); строка подключения — `ConnectionStrings__IntegrationConnection` (переменная окружения или `appsettings.integration.json`, плейсхолдер `CHANGE_ME`). Без доступного PostgreSQL интеграционные тесты явно пропускаются (ADR-3), юнит-тесты выполняются всегда.

Полный локальный гейт: `build.cmd` (restore → rebuild → test → `dotnet format --verify-no-changes` → build-server shutdown).

## Структура решения

29 проектов, строгие слои без обратных ссылок: `Api → Services → Repositories → Context → Entities`; `Web → Api.Client → Api.Models`; `Importer → Services / Parsing / Context`. Контракты вынесены в `*.Contracts`, константы валидации — в `DumaLens.Entities.ValidationConstants`. Подробно — [Docs/05-architecture.md](Docs/05-architecture.md).

## Документация

[Docs/](Docs/README.md) — замысел и ТЗ, паспорт данных с контрольными суммами, функциональность, архитектура и ADR, план этапов Э0–Э13, отчёты приёмки Э5–Э7 и Э9, спецификация UI Э8, аутентификация и роли Э9, функционал ролей (вариант A), начальные теги и официальные классификаторы, разворачивание без прав администратора (включая публикацию хостов и планировщик кроулера), отчёт о производительности и приёмка MVP (Э10). Конвенции для разработчиков и AI-агентов — [AGENTS.md](AGENTS.md).

## Лицензия

Код распространяется по лицензии **MIT** — см. [LICENSE](LICENSE). Данные голосований получены из открытых источников (vote.duma.gov.ru, архив data-dumaGovRu/vote), в состав репозитория не входят и остаются собственностью их правообладателей.