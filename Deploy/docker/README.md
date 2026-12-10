# DumaLens в Docker — однохостовое развёртывание

Стек: `db` (PostgreSQL 17), `api` (REST), `web` (Blazor Server), `nginx` (единственная точка входа),
`certbot` (продление сертификатов) и разовый `tools` (импорт архива, создание администратора).
Один образ `dumalens:local` содержит все три хоста: `/app/api`, `/app/web`, `/app/import`.

Замерено на 1 vCPU / 2 ГБ / 25 ГБ со срезом VIII созыва: 8 790 голосований, 465 депутатов,
3 112 законопроектов; база — 477 МБ логически (~1,1 ГБ на диске с WAL), контейнеры в простое —
207 МБ суммарно (web 63, api 102, db 35, nginx 4, certbot 3). Лимиты в compose — потолок, а не
потребление. На полном архиве I–VIII поднимайте память и `work_mem` (см. `.env.example`).

## Что нужно до начала

- Домен, A-запись которого уже указывает на сервер. Для `www` — тоже; если `www` не нужен,
  уберите `www.${DOMAIN}` из `nginx.conf.template` (две строки в `map` и один `server`).
- Docker 24+ с compose v2 **на сервере**; на машине сборки — Docker. Замеры: на рабочей машине
  с тёплым кешем сборка 49 с, на самом сервере (1 vCPU, аварийно) — 150 с; холодная с загрузкой
  `sdk:8.0` — 6–8 минут. Кеш сборки занимает ~2 ГБ, поэтому образ собирают заранее и переносят.
- Открытые 80/443 и 22.

## Состав каталога

```
Dockerfile               образ: api + web + importer на базе aspnet:8.0
docker-compose.yml       сервисы, лимиты памяти, тома; всё настраиваемое — через .env
nginx.conf.template      шаблон прокси с WebSocket для Blazor Server (рендерится при старте)
.env.example             шаблон секретов и настроек (копируется в .env, в git не попадает)
trim-archive.py          урезает vote-master.zip по диапазону дат
data/                    сюда кладётся архив для импорта (в git не попадает)
```

## 1. Настройки

```bash
cp .env.example .env && chmod 600 .env
openssl rand -base64 32     # в JWT_SIGNING_KEY
```

Заполнить в `.env`: `DOMAIN` (без схемы), `DB_PASSWORD`, `JWT_SIGNING_KEY`.
Остальные переменные необязательны — у всех есть значения по умолчанию.

## 2. Собрать образ (на машине с SDK)

```bash
# из корня репозитория
docker build -f Deploy/docker/Dockerfile -t dumalens:local .
# либо из этого каталога: docker compose build
```

Замер: с тёплым кешем на рабочей машине — 49 с, аварийно на самом сервере (1 vCPU) — 150 с,
холодная с загрузкой `sdk:8.0` — 6–8 минут. Образ 251 МБ, `docker save | gzip` ≈ 98 МБ. Если build-контейнер не может резолвить имена
(бывает, когда egress контейнеров урезан firewall'ом), собирайте через buildx с сетью хоста:
`docker buildx create --name hostnet --driver docker-container --driver-opt network=host --use`
и `docker buildx build --builder hostnet --network host ... --load .`.

## 3. Перенести образ на сервер

```bash
docker save dumalens:local | gzip > dumalens-image.tar.gz
scp dumalens-image.tar.gz root@СЕРВЕР:/opt/dumalens/
ssh root@СЕРВЕР
gunzip -c /opt/dumalens/dumalens-image.tar.gz | docker load
```

Вместо переноса можно публиковать образ в реестре и указать адрес в `DUMA_IMAGE`.

На сервер копируются `docker-compose.yml`, `nginx.conf.template`, `.env`, `data/` (архив для импорта).

## 4. Сертификат — до первого запуска

nginx не стартует, если файла сертификата нет. Поэтому сначала выпускаем сертификат на свободном
порту 80 (`--standalone`), и только потом поднимаем стек.

```bash
docker compose run --rm --entrypoint certbot -p 80:80 certbot certonly \
  --standalone -d ВАШ.ДОМЕН -d www.ВАШ.ДОМЕН \
  --email you@example.com --agree-tos --no-eff-email
```

Если `www` не используется — второй `-d` убрать, а из шаблона убрать блок `www`.
Сертификат ложится в том `certbot-conf`; дальше `certbot` в compose продлевает его каждые 12 часов,
`nginx` подхватывает по таймеру перезагрузки (см. раздел «Диагностика», если не подхватывает).

## 5. Запуск

```bash
docker compose up -d
docker compose ps          # db healthy, api/web/nginx running
```

При первом старте сервис `keys-init` выставляет владельца тома ключей DataProtection
(иначе приложение под пользователем `app` не сможет писать ключи) и завершается.

У `api` и `web` есть healthcheck: у `api` — `GET /health` (проверяет и базу), у `web` — `GET /favicon.ico`.
В образе нет `curl`, поэтому проверка идёт через `bash` и `/dev/tcp`. `web` стартует только после
`api: service_healthy`, так что первый запрос после выкатки не получает 502.

## 6. База и администратор

`import-archive --bulk` отключает FK-триггеры на весь сервер базы, поэтому `api` и `web`
должны быть остановлены:

```bash
docker compose stop api web
docker compose run --rm tools import-archive --zip /data/vote-master.zip --bulk --workers 1 --batch 200
docker compose run --rm tools create-admin --login admin --name "Администратор"
docker compose start api web
```

Миграции EF применяет импортёр (`MigrateAsync`) при любом импорте — отдельный `dotnet ef` не нужен.
Если менялась только схема (например, при обновлении), вместо импорта вызывается отдельная команда:

```bash
docker compose run --rm tools migrate
```

Временный пароль администратора печатается один раз, смена обязательна при первом входе.

Урезанный срез собирается заранее:

```bash
python trim-archive.py --zip vote-master.zip --from 2021-10-12 --out data/vote-master.zip
```

`verify` для урезанного импорта не запускать: паспорт архива рассчитан на все I–VIII.

## 7. Приёмка

Ожидаемые результаты, а не «страница открылась»:

```bash
curl -sI https://ВАШ.ДОМЕН/ | grep -Ei 'content-security-policy|permissions-policy|vary|strict-transport'
#  → CSP, Permissions-Policy, Vary: Accept-Encoding, HSTS присутствуют

curl -sI https://ВАШ.ДОМЕН/_framework/blazor.web.js -H 'Accept-Encoding: gzip' | grep -i content-encoding
#  → gzip (без text/javascript в gzip_types файл уходит несжатым, 187 КБ вместо 63 КБ)

curl -s -o /dev/null -w '%{http_code}\n' -H 'Host: evil.example' https://ВАШ.ДОМЕН/
#  → соединение закрывается (nginx вернёт 444)

curl -s -o /dev/null -w '%{http_code}\n' -X POST -H 'Content-Type: application/json' -d '' \
  https://ВАШ.ДОМЕН/_blazor/negotiate
#  → 200 (цепь Blazor доступна)

for i in $(seq 1 30); do curl -s -o /dev/null -w '%{http_code}\n' https://ВАШ.ДОМЕН/deputies & done | sort | uniq -c
#  → большинство 200 и часть 429: лимит частоты работает
```

## Обновление приложения

Код меняется только пересборкой образа; на сервере файлы внутри контейнера не правят.

```bash
# локально
docker build -f Deploy/docker/Dockerfile -t dumalens:local .
docker save dumalens:local | gzip > dumalens-image.tar.gz
scp dumalens-image.tar.gz root@СЕРВЕР:/opt/dumalens/

# на сервере: сохранить текущий образ для отката и загрузить новый
cd /opt/dumalens
docker tag dumalens:local dumalens:prev
gunzip -c dumalens-image.tar.gz | docker load
docker compose up -d --no-deps api && sleep 5
docker compose up -d --no-deps web
```

Перезапуск `web` рвёт открытые цепи Blazor: вкладки покажут «Attempting to reconnect» до
перезагрузки страницы. Токены входа переживают — ключи лежат в томе `dp-keys`, а не в образе.
Если старую вкладку не перезагрузить, она продолжит работать со старыми `ui.js`/`app.css` и новым
серверным кодом: вызов несуществующей JS-функции даёт «Не удалось начать скачивание файла».
Ассеты запрашиваются с меткой версии (`ui.js?v=…`) и `Cache-Control: no-cache`, поэтому обычная
перезагрузка страницы сразу даёт согласованный комплект.
Откат: `docker tag dumalens:prev dumalens:local && docker compose up -d --no-deps api web`.

Миграции, если менялась схема, применяются **до** запуска новых контейнеров:

```bash
docker compose run --rm tools migrate      # покажет, что применено, и обновит схему
```

Держите миграции аддитивными (добавление колонки/индекса): откат образа схему не откатывает.

## Память и диск

| Сервис | Лимит по умолчанию | Переменная |
|---|---|---|
| db | 512 МБ (+ `shm_size 256m`) | `DB_MEM_LIMIT` |
| api | 384 МБ | `API_MEM_LIMIT` |
| web | 448 МБ | `WEB_MEM_LIMIT` |
| nginx | 64 МБ | `NGINX_MEM_LIMIT` |
| certbot | 64 МБ | — |

Итого ~1,8 ГБ из 2 ГБ — на грани. Если `docker stats` показывает упор в лимит, поднимайте
значение в `.env` и добавляйте swap. `.NET` в контейнере видит cgroup-лимит и держит кучу в нём.

Экспорт CSV/JSON на лимит строк памятью не ограничен: Api пишет файл в тело ответа порциями по
`EXPORT_CHUNK_SIZE` строк (по умолчанию 1000), Web складывает его во временный каталог контейнера
(`/tmp/dumalens-exports`) и отдаёт браузеру одноразовой ссылкой `/downloads/{key}` (живёт 10 минут,
файл удаляется после скачивания; оборванная загрузка ссылку не расходует). На диске контейнера web
нужен запас под этот каталог — до 512 МБ (32 файла; типовая выгрузка — десятки МБ, у JSON на
10 000 голосований ≈ 30 МБ), в памяти место не требуется. Сверх лимита вытесняются самые старые
файлы, файлы прошлого запуска (упавший экспорт, рестарт контейнера) удаляются при старте. Лимит строк
экспорта и размер порции задаются в `.env`: `EXPORT_MAX_ROWS` (по умолчанию 10 000) и
`EXPORT_CHUNK_SIZE` (1000).

Тома: `db-data` (477 МБ логически, ~1,1 ГБ файлами с WAL на срезе VIII), `dp-keys`
(ключи DataProtection), `certbot-conf`, `certbot-www`.

## Бэкап

```bash
docker compose exec -T db pg_dump -U dumalens -Fc dumalens > dumalens-$(date +%F).dump
```

Восстановление: `pg_restore -U dumalens -d dumalens --clean файл`, затем обязательно `ANALYZE`.
Дампы держите вне сервера: локальный диск — единственная копия, пока не настроен вывоз.

## Что закрыто намеренно

- `api` и `db` наружу не публикуются: браузер обращается только к `web`, `web` — к `api` по
  внутренней сети. Поэтому `Cors:AllowedOrigins` в production не нужен.
- Запросы с чужим `Host` закрываются без ответа.
- Публичной регистрации нет: пользователей заводит администратор.
- Swagger включён только в `Development`.
- Пароль администратора печатается один раз при `create-admin`.

## Диагностика

| Симптом | Причина и что смотреть |
|---|---|
| `nginx` падает при старте | нет файла сертификата (шаг 4) или не задан `DOMAIN`: `docker compose logs nginx` |
| сервис висит `unhealthy` | `docker inspect --format '{{json .State.Health.Log}}' dumalens-api-1` —
  в логе видно, что именно не ответило (порт, `/health`, база) |
| `web` пишет `permission denied` в `/home/app/.aspnet` | не выполнился `keys-init`: `docker compose up -d keys-init && docker compose up -d web` |
| белый экран, в консоли браузера блокировки | слишком строгий CSP: `docker compose exec nginx nginx -T \| grep -A3 Content-Security` |
| 429 на обычной навигации | низкий `RATE_LIMIT_BURST`; смотрите `nginx` лог `limiting requests` |
| сертификат не подхватился после продления | `docker compose exec nginx nginx -s reload` (или таймер перезагрузки на хосте) |
| пустая страница вместо данных | `api` не поднялся: `docker compose logs api`, затем `curl` на `/health` внутри сети |
