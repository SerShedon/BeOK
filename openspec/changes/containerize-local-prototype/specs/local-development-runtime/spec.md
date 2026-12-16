# Spec Delta

## Purpose

Define how developers run and verify the existing BeOK browser prototype through a local container without implying server-side persistence or production readiness.

## ADDED Requirements

### Requirement: Containerized Local Prototype
The project SHALL provide a Docker Compose service that builds and runs the existing static frontend and Node.js server, publishes the configured local application port, and reports whether the HTTP application is responding.

#### Scenario: Start the prototype with Compose
- **WHEN** a developer runs `docker compose up --build` from the repository root
- **THEN** Compose builds the application image and serves the prototype on host port 4173

#### Scenario: Check application health
- **WHEN** the container health check runs while the server is responding
- **THEN** Compose reports the application container as healthy

#### Scenario: Keep prototype data in the browser
- **WHEN** a user records prototype data while using the containerized app
- **THEN** the existing browser `localStorage` remains the data store and the container does not claim to persist user data

#### Scenario: Run without Docker
- **WHEN** a developer starts the application directly with Node.js and no host or port override
- **THEN** the server remains available at `127.0.0.1:4173`
