# Местный календарный день

## Why

Сейчас график и фильтр журнала используют UTC, а время записи отображается по месту. Рядом с полуночью запись можно найти под другой датой.

## What Changes

Браузер передаёт зону устройства через [Intl.DateTimeFormat().resolvedOptions().timeZone](https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Global_Objects/Intl/DateTimeFormat/resolvedOptions). API проверяет её и сохраняет вместе с серверной меткой UTC. [PostgreSQL timestamptz](https://www.postgresql.org/docs/current/datatype-datetime.html#DATATYPE-TIMEZONES) не сохраняет исходную зону. Язык интерфейса и смещение UTC не заменяют идентификатор зоны.

Для календарного дня сервер переводит начало этой и следующей местной даты в UTC. Начало включается, конец исключается. [Календарные сутки могут отличаться от 24 часов](https://www.postgresql.org/docs/current/functions-datetime.html#FUNCTIONS-DATETIME-OPERATORS).

Согласовать календарь экранов без изменения правил P-01. Сценарии переезда и выбора домашней зоны отложены до первого обращения.
