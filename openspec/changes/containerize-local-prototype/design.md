# Design

## Context

BeOK is a static HTML/CSS/JavaScript application served by the repository's dependency-free Node.js `server.mjs`. User data is stored in each browser's `localStorage`. There is no application API or server-side persistence to containerize.

## Goals / Non-Goals

**Goals:**
- Build a small image that runs the current prototype without installing runtime dependencies.
- Make the server reachable through a port published by Docker Compose.
- Keep the process non-root and expose a health signal for local orchestration.
- Run the existing Node test suite during image build.

**Non-Goals:**
- Add PostgreSQL, an API, authentication, or server-side storage.
- Add Kubernetes, CI/CD, production secrets, or cloud deployment configuration.
- Change browser-side data ownership or migrate `localStorage` data.

## Decisions

1. Use the official Node 22 Alpine image and a multi-stage Dockerfile; the build stage runs `node --test energy.test.mjs` and the runtime stage contains only the files needed to serve the application.
2. Run the runtime process as the built-in unprivileged `node` user.
3. Configure host and port through `HOST` and `PORT`; preserve the current direct-run defaults (`127.0.0.1:4173`) and set `0.0.0.0:4173` in the container.
4. Use one Compose service for the current app. Keep browser `localStorage` outside the container; there are no application data volumes.

## Risks / Trade-offs

- The first image build requires access to the Node image registry unless the base image is already cached.
- The app is available only while the container is running; the current prototype has no server-side state to preserve.
- This local container setup does not imply production readiness or introduce any of the planned backend infrastructure.

## Open Questions

- None for this containerization increment.
