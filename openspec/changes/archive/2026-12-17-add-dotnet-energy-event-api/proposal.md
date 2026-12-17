# Proposal

## Why

Текущий прототип сохраняет журнал потерь и восстановителей энергии в `localStorage` браузера. Первый прикладной серверный срез переносит этот законченный сценарий на ASP.NET Core и PostgreSQL, сохраняя текущий интерфейс. Исходно работа выполнялась тремя последовательными change'ами (`add-dotnet-energy-event-api`, `refactor-dotnet-api-structure`, `improve-energy-event-domain-model`); они объединены в один финальный change для единого архива.

## What Changes

- Добавить ASP.NET Core Web API на C# для получения, создания и удаления событий энергобаланса.
- Хранить события в PostgreSQL через Entity Framework Core; новая база начинается пустой.
- Представлять вид события типобезопасным enum `EnergyEventKind`, хранить его как `smallint` и сохранять на HTTP-границе значения `drainer`/`restorer`.
- Перестроить API в стандартную структуру: контроллеры, application service, отдельные request/response DTO, typed configuration и `.editorconfig`.
- Читать connection strings и CORS origins из `appsettings.*.json` и environment variables, а не из кода.
- Подключить существующий интерфейс к API для журнала событий, оставив план восстановления и check-in в `localStorage` до следующих срезов.
- Запускать frontend, API и PostgreSQL через Docker Compose; публиковать API только на loopback-интерфейсе.
- Добавить автоматические unit- и integration-тесты API (реальный PostgreSQL через Testcontainers) с `FluentAssertions`.

## Capabilities

### New Capabilities
- `energy-event-api`: API, PostgreSQL-хранилище и доменная модель журнала потерь и восстановителей энергии.

### Modified Capabilities
- `local-development-runtime`: локальное окружение включает frontend, ASP.NET Core API и PostgreSQL; фиксируются структура .NET API, единый стиль C# и XML-документация доменной модели.

## Impact

- Добавляются проекты .NET API и тестов, EF Core-модель/миграции, PostgreSQL и Testcontainers в Compose.
- `EnergyEvent.Kind` внутри backend и физический тип колонки PostgreSQL меняются на `smallint`; существующие строковые данные конвертируются миграцией.
- Поля и пользовательское поведение текущего журнала сохраняются; идентификатор и время создания генерируются API.
- Исторические записи из браузерного `localStorage` не переносятся; при первом запуске PostgreSQL новая и пустая.
- API не предназначен для публикации в сеть: аутентификация и пользовательское разделение данных не входят в этот локальный срез.
