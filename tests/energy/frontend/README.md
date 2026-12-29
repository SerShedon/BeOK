# tests/energy/frontend

Модульные тесты Pinia и API-клиента используют `node:test`, Vite и зависимости SPA.
Из `src/energy/frontend` после `npm ci` запусти `npm test`. Пример — [stores.test.mjs](stores.test.mjs).

Для [браузерных проверок](../../../docs/browser-tests.md) перейди в `tests/energy/frontend/e2e`.
В этом каталоге отдельный `package.json`, а `npm test` запускает Playwright.
