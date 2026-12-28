## ADDED Requirements

### Requirement: Edit journal event
POST /api/energy-events/{id} SHALL обновлять только свою запись по правилам создания, сохраняя id и время.

#### Scenario: Correction
- **WHEN** владелец меняет тип влияния
- **THEN** обновляются журнал и сводка без создания дубликата, чужая или отсутствующая запись возвращает 404
