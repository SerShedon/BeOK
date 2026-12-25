# Proposal

## Why

Сценарии health-signals и медицинских предупреждений требуют отдельного темпа согласования и проверки. Выделение в отдельный change позволяет развивать safety-guidance независимо от других capability.

## What Changes

- Добавить capability `burnout-health-signals` в изолированном change.
- Описать red-flag эскалацию, guidance по срочности обращения и границы рекомендаций по анализам.

## Capabilities

### New Capabilities
- `burnout-health-signals`: безопасные рекомендации по красным флагам, подготовке к консультации и обсуждению анализов со специалистом.

### Modified Capabilities
- None.

## Impact

- Появится отдельный поток задач с повышенным вниманием к safety copy и policy-формулировкам.
- Верификация будет включать сценарии обычной и критической эскалации.
