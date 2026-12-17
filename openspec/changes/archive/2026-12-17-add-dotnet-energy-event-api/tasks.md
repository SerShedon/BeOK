# Tasks

## 1. Спецификация и серверное хранилище

- [x] 1.1 Зафиксировать контракт CRUD API, поля события, ограничения валидации и сценарии пустой базы.
- [x] 1.2 Создать ASP.NET Core API, доменную модель, EF Core PostgreSQL provider и начальную EF migration.
- [x] 1.3 Реализовать чтение, создание и удаление событий с серверной генерацией UUID/времени и корректными HTTP-ответами.
- [x] 1.4 Ограничить CORS разрешёнными loopback-origin и опубликовать API только на `127.0.0.1`.

## 2. Подключение интерфейса и локальная среда

- [x] 2.1 Добавить API-клиент в текущий интерфейс для начальной загрузки, создания и удаления событий.
- [x] 2.2 Показывать ошибки API и подтверждать изменения только после ответа сервера; не читать/писать журнал событий через `localStorage`.
- [x] 2.3 Расширить Docker Compose сервисами API и PostgreSQL с health checks и сохраняемым именованным volume; обеспечить пустую БД при новой установке.
- [x] 2.4 Обновить документацию запуска, тестирования и явного сброса локальной БД.

## 3. Структура API

- [x] 3.1 Вынести request/response DTO в `Contracts` и HTTP endpoints в `Controllers`.
- [x] 3.2 Вынести CRUD-операции журнала в `IEnergyEventService`/`EnergyEventService`.
- [x] 3.3 Вынести health endpoints, регистрацию сервисов и применение migrations из `Program.cs`.

## 4. Конфигурация и стиль

- [x] 4.1 Вынести Development/Docker connection strings из launch settings/кода в конфигурацию окружений и оставить environment variable overrides.
- [x] 4.2 Вынести CORS origins в typed configuration без fallback URLs в `Program.cs`.
- [x] 4.3 Добавить `.editorconfig` с правилами именования и форматирования C#.
- [x] 4.4 Обновить README и архитектурное описание структуры API.

## 5. Совместимость рефакторинга

- [x] 5.1 Сохранить текущие endpoint paths, JSON shape и HTTP status codes.
- [x] 5.2 Обновить тестовую fixture под новую структуру без изменения сценариев.
- [x] 5.3 Проверить сборку и существующие API/frontend проверки.

## 6. Доменная модель и хранение

- [x] 6.1 Заменить строковые константы вида события на `EnergyEventKind` enum и API mapping.
- [x] 6.2 Настроить EF Core `smallint` conversion и numeric check constraints.
- [x] 6.3 Добавить миграцию, конвертирующую существующие строковые значения, и обновить model snapshot.
- [x] 6.4 Добавить XML-описания для всех свойств `EnergyEvent`.

## 7. Тесты и пакеты

- [x] 7.1 Добавить необходимые тестовые пакеты через NuGet PackageReference.
- [x] 7.2 Добавить unit-тесты `EnergyEventService` на изолированных EF Core InMemory контекстах.
- [x] 7.3 Переписать существующие C# assertions на FluentAssertions.
- [x] 7.4 Добавить unit-тесты доменной валидации событий на C#.
- [x] 7.5 Добавить API integration-тесты с временной PostgreSQL через Testcontainers: список, создание, удаление, валидация и сохранение между HTTP-запросами.
- [x] 7.6 Сохранить и запустить все существующие тесты Node.js.

## 8. Проверка

- [x] 8.1 Проверить API JSON compatibility и применить PostgreSQL migration к базе.
- [x] 8.2 Запустить build, unit-тесты, форматирование и frontend-тесты.
- [x] 8.3 Запустить PostgreSQL-backed API integration-тесты (Docker/Testcontainers); 22 API-теста прошли.
- [x] 8.4 Проверить сборку Compose, health checks, HTTP flow через браузерный API, сохранение после пересоздания API-контейнера и сохранение volume при обычном обновлении Compose.
