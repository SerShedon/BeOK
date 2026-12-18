# Proposal

## Why

Текущий интерфейс BeOK — это один большой vanilla-JS файл `app.js` (~665 строк), который вручную управляет DOM, формами, диапазонами и рендером через `querySelector`/`createElement`. Доменная логика уже перенесена на ASP.NET Core (журнал, недельная аналитика, план восстановления и check-in), но сам клиент остаётся хрупким: состояние хранится в глобальном объекте `state`, обновления делаются точечными `render*()`-функциями, а при росте продукта (новые экраны, продуктовая аналитика, health signals) поддерживать это без компонентной модели и типизации тяжёло.

Проект уже выбрал направление фронтенда — **Vue 3** (`docs/architecture.md`). Этот change переводит локальный MVP на **Vite + SFC + TypeScript + Pinia**, сохраняя тонкий клиент и текущее поведение (same-origin через `server.mjs`, proxy `/api`). Выбран вариант A: `server.mjs` раздаёт собранный `dist/` и проксирует `/api`, а Vite используется для сборки и dev-режима.

## What Changes

- Добавляется минимальный Vite-проект: `package.json`, `vite.config.ts`, `tsconfig.json`, `index.html` как точка входа Vite, `src/main.ts`, `src/App.vue`.
- Компонентная структура SFC: форма события, журнал, сводка периода, инсайты (потери/восстановители, quick wins, действия), конструктор плана восстановления, ежедневный check-in.
- Pinia-сторы для состояния (`energy`, `recovery`) с async-действиями, вызывающими API; компоненты не держат бизнес-логику.
- Типизированный API-клиент (`src/api/client.ts`, `src/api/types.ts`) с разбором `ValidationProblemDetails`/problem+json — поведение переносится один-в-один.
- `server.mjs` раздаёт `dist/` вместо корня репозитория и сохраняет proxy `/api`; добавляет SPA-fallback на `index.html` и типы для бандла/ассетов.
- `Dockerfile` собирает фронт (build-стадия `npm ci && npm run build`) и раздаёт `dist/` из runtime-стадии на `node:22-alpine`.
- Dev-режим: Vite dev-сервер проксирует `/api` на API (см. `vite.config.ts`).
- Обновляются `README.md`, `docs/*` и `AGENTS.md` (команды, статус стека).
- Удаляются старые `app.js` (логика переходит в SFC/Pinia) и упоминания `node --test` там, где они ещё остались.

## Capabilities

### New Capabilities
- `vue-frontend`: Vue 3 SPA (Vite + SFC + TypeScript + Pinia), раздаваемая через `server.mjs` из `dist/`, остающаяся тонким клиентом API.

### Modified Capabilities
- `frontend-thin-client`: уточняется, что тонкий клиент реализован на Vue 3 с Vite/SFC/TS/Pinia, а рендер и состояние — компонентами и сторами без доменных расчётов.
- `local-development-runtime`: уточняется сборка фронта (Vite build → `dist/`) и dev-режим (Vite proxy), а `server.mjs` раздаёт `dist/`.

## Impact

- Новые файлы: `package.json`, `package-lock.json`, `vite.config.ts`, `tsconfig*.json`, `env.d.ts`, `src/**`.
- Изменятся: `server.mjs` (корень статики → `dist/`, SPA-fallback), `Dockerfile` (multi-stage build), `README.md`, `docs/architecture-overview.md`, `docs/architecture-mvp.md`, `docs/architecture.md`, `AGENTS.md`.
- Удаляются/заменяются: `app.js` (перестаёт быть точкой входа; логика распределяется по SFC и стору). `index.html` становится Vite-шаблоном с `<script type="module" src="/src/main.ts">`.
- Добавляется Node build-шаг в Docker; runtime остаётся `node:22-alpine`.
- Backend (ASP.NET Core + PostgreSQL) и его тесты не меняются; 55 тестов должны продолжать проходить.
