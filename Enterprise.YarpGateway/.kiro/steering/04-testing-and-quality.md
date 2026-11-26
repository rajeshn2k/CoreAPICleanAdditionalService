---
inclusion: auto
name: gateway-testing-standards
description: Use when creating or modifying tests, proxy behavior, authentication, rate limiting, resilience, health checks, telemetry, or CI quality gates.
---
# Testing and quality standards

- Every requirement must map to one or more automated tests.
- Unit-test policy logic and custom middleware without requiring live backend services.
- Integration-test the actual ASP.NET Core pipeline and YARP forwarding using controllable test backends.
- Verify all HTTP methods (GET, POST, PUT, DELETE), path suffixes, query strings, request bodies, response bodies, status codes and headers.
- Verify unknown routes, malformed requests and unavailable destinations.
- Security tests must prove spoofed `X-User-*` headers are removed, invalid JWTs are rejected, and only validated claims are forwarded.
- Test rate-limit partitioning, 429 behavior and `Retry-After` behavior if configured.
- Test circuit-open behavior, recovery, timeout behavior and cancellation.
- Test correlation ID missing, valid, invalid, oversized and untrusted-source cases.
- Test forwarded headers behind both trusted and untrusted proxy scenarios.
- Add smoke tests and deployment configuration validation.
- Never claim a test passed unless its command completed successfully and the result was inspected.
- Prefer deterministic tests; do not rely on real public identity providers or internet connectivity in unit tests.
