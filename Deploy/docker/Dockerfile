# syntax=docker/dockerfile:1
# DumaLens: один образ с тремя хостами (api, web, importer).
# Сборка из корня репозитория: docker build -f Deploy/docker/Dockerfile -t dumalens:local .
# На сервере собирать не нужно (1 vCPU / 2 ГБ): образ собирается на машине с SDK и переносится
# через docker save | docker load либо через реестр.

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Пакеты NuGet восстанавливаем только для трёх публикуемых проектов (тесты не нужны).
# Контекст копируется целиком — слой restore не кэшируется между сборками,
# зато не ломается при добавлении проектов (для тестового образа это дешевле).
COPY . .
RUN dotnet restore DumaLens.Api/DumaLens.Api.csproj \
 && dotnet restore DumaLens.Web/DumaLens.Web.csproj \
 && dotnet restore DumaLens.Importer/DumaLens.Importer.csproj

RUN dotnet publish DumaLens.Api/DumaLens.Api.csproj -c Release -o /out/api --no-restore --nologo \
 && dotnet publish DumaLens.Web/DumaLens.Web.csproj -c Release -o /out/web --no-restore --nologo \
 && dotnet publish DumaLens.Importer/DumaLens.Importer.csproj -c Release -o /out/import --no-restore --nologo

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

ENV DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_NOLOGO=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    ASPNETCORE_ENVIRONMENT=Production \
    TZ=Europe/Moscow

COPY --from=build /out/api /app/api
COPY --from=build /out/web /app/web
COPY --from=build /out/import /app/import

# Кольцо ключей DataProtection (шифрует токены в браузере): монтируется томом в compose.
# Каталог принадлежит пользователю app, иначе приложение под ним не сможет писать ключи.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /data \
 && chown -R app:app /home/app/.aspnet

ENV HOME=/home/app
WORKDIR /app

# По умолчанию процесс не root (compose это дублирует явно)
USER app