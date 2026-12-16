# Proposal

## Why

The current BeOK prototype is started directly with Node.js on the developer machine. A small Docker Compose setup will make the existing application easier to run consistently while keeping the implementation and deployment boundary intentionally simple.

## What Changes

- Package the existing static frontend and Node.js file server in a non-root Docker image.
- Provide a Docker Compose service with a health check and a host-published port.
- Document container-based and direct Node.js startup.

## Capabilities

### New Capabilities
- `local-development-runtime`: run and verify the existing BeOK prototype locally in a container.

### Modified Capabilities
- None.

## Impact

- Adds Dockerfile, Docker Compose configuration, and Docker build exclusions.
- The server bind address and port become configurable for container networking.
- The browser continues to own prototype data through `localStorage`; this change does not add an API, database, or production deployment setup.
