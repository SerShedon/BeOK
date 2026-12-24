# ci-cd Specification

## Purpose

Определить непрерывную интеграцию BeOK на GitHub Actions и автоматическое сопровождение зависимостей через Dependabot.

## Requirements

### Requirement: CI-проверки на каждый push и pull request
GitHub Actions ДОЛЖЕН на каждый push в `master` и каждый pull request запускать отдельные джобы: сборку frontend, сборку backend, тесты и валидацию конфигурации.

#### Scenario: Frontend собирается
- **WHEN** происходит push/PR в `master`
- **THEN** выполняется `npm ci`, `npm test`, `npm run typecheck` и `npm run build`, джоба `frontend` падает при ошибке

#### Scenario: Backend собирается
- **WHEN** происходит push/PR в `master`
- **THEN** выполняется `dotnet build BeOk.slnx`, джоба `backend` падает при ошибке сборки

#### Scenario: Тесты проходят
- **WHEN** происходит push/PR в `master`
- **THEN** выполняется `dotnet test BeOk.slnx` (unit + интеграционные на Testcontainers), джоба `tests` падает при провале

#### Scenario: Валидация конфигурации и стиля
- **WHEN** происходит push/PR в `master`
- **THEN** выполняются `docker compose config --quiet` и `dotnet format BeOk.slnx --verify-no-changes`, джоба `validate` падает при нарушении

### Requirement: Единые line endings и формат кода
Репозиторий ДОЛЖЕН использовать LF во всех текстовых файлах (в индексе и рабочей копии) и проходить `dotnet format --verify-no-changes` без изменений.

#### Scenario: Рабочая копия на Windows
- **WHEN** разработчик клонирует репозиторий на Windows
- **THEN** `.gitattributes` (`* text=auto eol=lf`) отдаёт файлы с LF, и `dotnet format --verify-no-changes` проходит локально так же, как в CI

### Requirement: Автоматические обновления зависимостей
Dependabot ДОЛЖЕН еженедельно проверять обновления для NuGet, npm, GitHub Actions и Docker-образов и открывать PR.

#### Scenario: Появилось обновление пакета
- **WHEN** выходит новая версия пакета NuGet/npm или образа
- **THEN** Dependabot открывает PR, который прогоняется CI

#### Scenario: Обновление невозможно
- **WHEN** Dependabot не может создать PR (конфликт зависимостей и т.п.)
- **THEN** об этом можно узнать в Insights → Dependency graph → Dependabot (и по email-уведомлениям), это описано в README

### Requirement: Автоматический запуск Playwright
CI ДОЛЖЕН выполнять браузерные проверки отдельными заданиями на push и pull request в master.

#### Scenario: Рабочие процессы и доступность
- **WHEN** выполняется задание browser
- **THEN** в Linux выполняются сценарии изолированного демо, проверки axe и вход через Keycloak в Compose

#### Scenario: Сравнение снимков
- **WHEN** выполняется задание visual
- **THEN** в Windows сравниваются эталоны «Недели» на двух ширинах без автоматического обновления
