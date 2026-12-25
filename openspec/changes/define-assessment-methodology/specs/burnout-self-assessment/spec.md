## MODIFIED Requirements

### Requirement: Structured Symptom Assessment
Система SHALL показывать частоту по четырём зонам за последние семь дней без вычисления вероятности выгорания и без категорий риска.

#### Scenario: Complete assessment and receive profile
- **WHEN** пользователь отвечает на все вопросы
- **THEN** результат и история показывают частоту по каждой зоне отдельно, включая редкие и частые проявления

#### Scenario: Handle incomplete assessment safely
- **WHEN** пропущен обязательный вопрос
- **THEN** система предлагает дополнить ответы и не создаёт запись в истории

## ADDED Requirements

### Requirement: Comparable assessments
Система SHALL сравнивать только сопоставимые ответы.

#### Scenario: Different scales
- **WHEN** предыдущая оценка использовала несовместимую шкалу
- **THEN** обе записи доступны с датами, а вместо тренда показана причина отсутствия сравнения
