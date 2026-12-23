# Design tokens фронтенда

Дизайн-токены BeOK — это CSS custom properties в `src/energy/frontend/styles.css`, объявленные в `:root`. Рефакторинг `styles.css` на токены прошёл без визуальных изменений: все 146 CSS-правил после подстановки `var()` дают те же значения, что и до рефакторинга.

Документ описывает структуру токенов, соответствие старым именам и то, что ещё предстоит нормализовать при редизайне.

## Уровни токенов

Токены разделены на три уровня. Правила ниже `:root` используют **только семантические** и служебные токены; примитивы и hex-цвета в правилах запрещены.

### 1. Примитивы — `--palette-*`

Сырая палитра (оттенки леса, тумана, песка, коралла, бирюзы, золота и альфа-цвета). Напрямую в правилах не используются — только в семантических токенах внутри `:root`.

| Группа | Токены | Назначение |
| --- | --- | --- |
| `--palette-forest-*` | `200`, `300`, `400`, `450`, `700`, `800`, `900` | Тёмный «лесной» фон, текст на тёмном |
| `--palette-mist-*` | `100`…`900` | Нейтральные текст и границы на светлом |
| `--palette-sand-*` | `0`, `100`, `150`, `200`, `300`, `400` | Светлые поверхности, текст на акценте |
| `--palette-coral-*` | `100`, `300`, `500`, `700` | Бренд-акцент |
| `--palette-teal-*` | `100`, `500` | Восстановление / успех |
| `--palette-gold-*` | `100`, `200`, `300`, `500`, `700` | Подсказки / быстрые победы |
| `--palette-alpha-shadow`, `--palette-alpha-focus` | rgba | Полупрозрачные тени и фокус |

### 2. Семантика

Описывает роль, а не цвет. Новый цвет или тема меняется здесь, а не в правилах.

| Категория | Токены |
| --- | --- |
| Текст | `--text-primary`, `--text-secondary`, `--text-tertiary`, `--text-placeholder`, `--text-brand`, `--text-strong`, `--text-on-accent`, `--text-on-highlight` |
| Текст на тёмном | `--text-on-dark-strong`, `--text-on-dark`, `--text-on-dark-secondary`, `--text-on-dark-muted`, `--text-on-dark-label`, `--text-on-dark-subtle`, `--text-on-dark-eyebrow` |
| Поверхности | `--surface-page`, `--surface-card`, `--surface-input`, `--surface-muted`, `--surface-inverse` |
| Границы | `--border-subtle`, `--border-default`, `--border-on-dark` |
| Акцент (бренд) | `--accent`, `--accent-strong`, `--accent-soft` |
| Позитив (восстановление) | `--positive`, `--positive-soft` |
| Подсказки | `--highlight`, `--highlight-strong`, `--highlight-soft`, `--highlight-border`, `--highlight-border-strong` |

### 3. Служебные — форма и взаимодействие

| Категория | Токены |
| --- | --- |
| Радиусы | `--radius-sm`, `--radius-circle`, `--radius-pill` |
| Толщины линий | `--border-width-thin`, `--border-width-accent`, `--border-width-heavy` |
| Тени | `--shadow-card`, `--shadow-focus`, `--shadow-ring` |
| Фокус | `--focus-ring`, `--focus-offset` |
| Переходы | `--transition-base` |

## Переименование старых переменных

| Было | Стало | Примечание |
| --- | --- | --- |
| `--ink` | `--text-primary` | |
| `--muted` | `--text-secondary` | |
| `--soft-muted` | `--text-tertiary` | |
| `--paper` | `--surface-page` | |
| `--surface` | `--surface-card` | |
| `--surface-alt` | `--surface-muted` | |
| `--line` | `--border-subtle` | |
| `--line-strong` | `--border-default` | |
| `--navy` | `--surface-inverse` / `--text-strong` | Фон шапки/футера vs. тёмный текст |
| `--navy-soft` | `--text-brand` | |
| `--coral` | `--accent` | |
| `--coral-dark` | `--accent-strong` | |
| `--coral-pale` | `--accent-soft` | |
| `--teal` | `--positive` | |
| `--teal-pale` | `--positive-soft` | |
| `--gold` | `--highlight` | |
| `--gold-pale` | `--highlight-soft` | |
| `--shadow` | `--shadow-card` | |

Часть семантических токенов (`--text-on-dark-*`, `--highlight-strong`, `--highlight-border*`, `--shadow-focus`, `--shadow-ring`, `--focus-ring`, `--focus-offset`, `--transition-base`, `--border-width-*`, `--radius-*`) выделена из повторяющихся значений прямо в правилах — это не переименование, а новые роли.

## Правила использования

- В правилах ниже `:root` — только `var(--semantic)` / `var(--service)`. Hex/rgba и `--palette-*` — только внутри `:root`.
- Новый цвет сначала добавляется примитивом, затем получает семантическое имя; длинные цепочки семантики не строятся.
- Компонентные токены (если понадобятся) добавляются поверх семантики, например `--button-primary-bg: var(--accent)`.
- Тёмная тема в будущем реализуется переопределением семантических токенов (например, в `@media (prefers-color-scheme: dark)` или `[data-theme="dark"]`), без изменения правил.

## Как проверено, что вид не изменился

Перед и после рефакторинга сравнивались исходный и новый `styles.css`: старые `var(--old)` подставлялись как `var(--new)` с раскрытием до примитивов, hex нормализовывался (`#fff` → `#ffffff`). Результат: все 146 правил совпали. Дополнительно проверены `npm run typecheck`, `npm run build` и рендер собранной сборки в браузере (desktop 943×810 и mobile 390×844): размер DOM, вычисленные `background-color`/`color` и скриншоты соответствуют исходному виду.

## Что пока НЕ токенизировано

Осознанно оставлено на этап редизайна, чтобы токен-проход не сдвинул текущую вёрстку:

- **Отступы и размеры** — в правилах 57+ px-значений (`5px`, `6px`, `7px`, `9px`, `11px`, `13px`, `15px`, `18px`, `21px`, `22px`, `23px`, `24px`, `25px`, `27px`, `28px`, `30px`, `34px`, `38px`, `40px`, `42px`, `48px`, `54px`, `72px`, `84px`, `96px` и т. д.). Они не ложатся в единую шкалу; нормализация сдвинет layout.
- **Типографика** — семейство шрифта задано в `body`, размеры и `font-weight` разбросаны по правилам (`0.64rem`…`5rem`, веса `600`…`800`, `line-height` `0.95`…`1.45`).
- **Брейкпоинты** — `820px` и `560px` захардкожены в `@media`.
- **Сетка и контейнер** — `min(1180px, calc(100% - 48px))`, `min-width: 320px`, колонки `workspace-grid`/`insights-grid`/`action-item`.

### Предложение шкал для редизайна

Черновик, который стоит утвердить вместе с макетами:

```css
/* Отступы: база 4px */
--space-1: 4px;  --space-2: 8px;  --space-3: 12px; --space-4: 16px;
--space-5: 20px; --space-6: 24px; --space-8: 32px; --space-10: 40px;
--space-12: 48px; --space-16: 64px; --space-20: 80px; --space-24: 96px;

/* Типографика */
--font-sans: Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif;
--font-size-xs: 0.75rem;   /* 12 */
--font-size-sm: 0.875rem;  /* 14 */
--font-size-base: 1rem;    /* 16 */
--font-size-lg: 1.25rem;   /* 20 */
--font-size-xl: 1.5rem;    /* 24 */
--font-size-2xl: 2rem;     /* 32 */
--font-size-display: clamp(2.5rem, 6vw, 4.5rem);
--leading-tight: 1.1; --leading-normal: 1.45;
--weight-regular: 400; --weight-medium: 600; --weight-bold: 750;

/* Раскладка */
--container-max: 1180px;
--breakpoint-md: 820px;
--breakpoint-sm: 560px;
```

При переходе на шкалу каждое значение из правил нужно сопоставить ближайшему токену; визуальные сдвиги в пределах 1–4px ожидаемы и проверяются на макетах, а не автоматическим сравнением.
