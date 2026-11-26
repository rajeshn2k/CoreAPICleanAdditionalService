# Implementation tasks — Enterprise .NET 10 YARP API Gateway

> Execute one task or one small task group at a time. Mark complete only after code, tests and evidence are reviewed.

## Phase 0 — Architecture approval
- [x] 0.1 Confirm gateway port, protected-route policy, JWT authority/audience and claim mapping.
- [x] 0.2 Decide ingress topology and trusted proxy/network ranges.
- [x] 0.3 Approve backend trust model (network isolation, mTLS or service identity).
- [ ] 0.4 Research and approve the exact YARP-compatible outbound resilience extension point; document ADR-003.
- [x] 0.5 Decide whether the 100/minute quota is per instance or globally distributed; document ADR-004.
- [x] 0.6 Approve timeout, breaker thresholds and SLO targets.

## Phase 1 — Solution foundation
- [x] 1.1 Create solution and `src/Gateway` ASP.NET Core project targeting `net10.0`.
- [x] 1.2 Add YARP and required packages using verified stable .NET 10-compatible versions.
- [x] 1.3 Configure nullable, analyzers, central package management and deterministic build settings.
- [x] 1.4 Add unit and integration test projects.
- [x] 1.5 Add configuration options, startup validation and environment separation.
- [x] 1.6 Verify clean build and baseline test execution.

## Phase 2 — YARP routing
- [ ] 2.1 Configure Books route and cluster.
- [ ] 2.2 Configure Persons route and cluster.
- [ ] 2.3 Configure Reviews route and cluster.
- [ ] 2.4 Verify collection and catch-all paths, methods, query strings and bodies.
- [ ] 2.5 Verify downstream response status, body and headers are preserved.
- [ ] 2.6 Add unmatched-route behavior and integration tests.

## Phase 3 — Edge identity and correlation
- [ ] 3.1 Implement correlation ID validation/generation middleware at the earliest application-controlled edge.
- [ ] 3.2 Add correlation ID to gateway-owned responses and structured logging scope.
- [ ] 3.3 Add JWT bearer authentication using configurable OIDC authority and audience.
- [ ] 3.4 Add authorization policy and route protection.
- [ ] 3.5 Implement a YARP request transform to remove inbound reserved identity headers and set validated identity claims.
- [ ] 3.6 Test missing, invalid, expired, wrong-issuer and wrong-audience JWTs.
- [ ] 3.7 Test spoofed `X-User-Id` and `X-User-Roles` headers.

## Phase 4 — Traffic protection
- [ ] 4.1 Implement configurable 100-per-60-second identity/IP rate limit.
- [ ] 4.2 Associate rate-limit policy with protected proxy routes.
- [ ] 4.3 Verify 429 response and partition isolation.
- [ ] 4.4 Implement request/concurrency limits where justified.
- [ ] 4.5 Implement and test per-cluster timeout using the approved YARP-compatible mechanism.
- [ ] 4.6 Implement and test per-cluster circuit breaker using the approved YARP-compatible mechanism.
- [ ] 4.7 Verify retry policy does not replay non-idempotent requests by default.

## Phase 5 — Forwarding and observability
- [ ] 5.1 Configure and test `X-Forwarded-For`, `X-Forwarded-Proto`, `X-Forwarded-Host`.
- [ ] 5.2 Configure trusted proxies/networks and test spoofing resistance.
- [ ] 5.3 Add structured logs with correlation/trace context.
- [ ] 5.4 Add OpenTelemetry tracing and metrics.
- [ ] 5.5 Add liveness and readiness endpoints.
- [ ] 5.6 Add safe ProblemDetails for gateway-owned errors.

## Phase 6 — Production readiness
- [ ] 6.1 Add Dockerfile and container health check.
- [ ] 6.2 Add graceful shutdown and deployment configuration.
- [ ] 6.3 Add secret/configuration management documentation.
- [ ] 6.4 Add dependency vulnerability scanning and SBOM generation in CI.
- [ ] 6.5 Add CI build, format, unit, integration and security test stages.
- [ ] 6.6 Add load/performance test plan and execute baseline.
- [ ] 6.7 Add operational runbook, dashboards and alert recommendations.
- [ ] 6.8 Perform security review and threat-model sign-off.
- [ ] 6.9 Final acceptance review against every requirement ID.

## Definition of Done
- All approved requirements are implemented and traceable to tests.
- Build, format verification, unit tests and integration tests pass.
- Security tests prove token validation and identity-header spoofing defenses.
- Routing tests cover all three backends and CRUD methods.
- Timeout and circuit breaker demonstrably protect YARP's actual outbound proxy requests.
- Rate-limit deployment scope is explicit and tested.
- No domain logic, persistence or database dependencies exist in the gateway.
- Production secrets are externalized; forwarded-header trust is explicitly configured.
- Deployment, health, observability and runbook documentation are reviewed.
