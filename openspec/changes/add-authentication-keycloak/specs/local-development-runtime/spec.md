# local-development-runtime Specification

## ADDED Requirements

### Requirement: Keycloak в локальном окружении
Локальный Docker Compose ДОЛЖЕН поднимать Keycloak рядом с frontend, API и PostgreSQL и импортировать realm `beok` из версионируемого JSON.

#### Scenario: Запуск с аутентификацией
- **WHEN** разработчик выполняет `docker compose up --build -d`
- **THEN** поднимаются Keycloak (loopback-порт) и realm `beok`, а frontend/API используют его для входа и проверки токена

#### Scenario: Realm как код
- **WHEN** контейнер Keycloak стартует впервые
- **THEN** realm `beok` (клиент `beok-frontend`, роль `user`, тестовый пользователь) импортируется из `keycloak/realm/beok-realm.json`
