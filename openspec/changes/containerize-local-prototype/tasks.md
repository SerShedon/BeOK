# Tasks

## 1. Containerize the existing local prototype

- [x] 1.1 Make the static server's bind host and port configurable while preserving direct-run defaults.
- [x] 1.2 Add a multi-stage Dockerfile that runs the existing test suite during build and creates a minimal non-root runtime image.
- [x] 1.3 Add a Docker Compose service with a loopback-only published port, restart policy, and HTTP health check.
- [x] 1.4 Add Docker build exclusions for repository metadata, documentation, and local tooling.
- [x] 1.5 Document Docker and direct Node.js startup, stop, and verification commands; clarify that user data remains in browser `localStorage`.
- [x] 1.6 Verify the image build, Compose health, HTTP response, existing tests, and clean Docker teardown.
