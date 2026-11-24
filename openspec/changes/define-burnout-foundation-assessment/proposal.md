# Proposal

## Why

После выделения завершенного инкремента `energy + recovery` требуется отдельный change для базового доменного контура и self-assessment, чтобы реализовывать этот поток независимо.

## What Changes

- Добавить capability `burnout-understanding`.
- Добавить capability `burnout-self-assessment`.
- Добавить доменную data-foundation для профиля состояния и истории самодиагностик.

## Capabilities

### New Capabilities
- `burnout-understanding`: структурирует причины выгорания и показывает релевантные факторы риска.
- `burnout-self-assessment`: проводит самодиагностику симптомов и выдает профиль риска/тяжести по зонам.

### Modified Capabilities
- None.

## Impact

- Реализация будет сфокусирована на контекстном опросе, профильной оценке и динамике переоценок.
- Появятся отдельные задачи по data-model и safety disclaimer для результатов самодиагностики.
