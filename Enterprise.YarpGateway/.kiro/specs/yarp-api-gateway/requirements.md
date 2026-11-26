# Requirements — Enterprise .NET 10 YARP API Gateway

## Status
Baseline for review. This is a design-first specification. Product owner / architect approval is required before implementation.

## 1. Purpose and scope
The system shall provide a single .NET 10 reverse-proxy entry point for Books, Persons and Reviews REST services. It shall centralize edge concerns while leaving domain behavior in backend services.

## 2. User stories and acceptance criteria

### Requirement 1 — Reverse proxy routing
**User story:** As an API consumer, I want to call one gateway endpoint so that requests are routed to the correct backend service.

- WHEN a request targets `/api/v1/books` or a descendant path, THE SYSTEM SHALL proxy it to `http://localhost:6001/api/v1/books` with the remaining path preserved.
- WHEN a request targets `/api/v1/persons` or a descendant path, THE SYSTEM SHALL proxy it to `http://localhost:6002/api/v1/persons` with the remaining path preserved.
- WHEN a request targets `/api/v1/reviews` or a descendant path, THE SYSTEM SHALL proxy it to `http://localhost:6003/api/v1/reviews` with the remaining path preserved.
- THE SYSTEM SHALL preserve HTTP method, query string, request body, downstream status code, response body and relevant response headers.
- THE SYSTEM SHALL return a gateway-owned not-found response for unmatched routes without forwarding the request.
- THE SYSTEM SHALL support GET, POST, PUT and DELETE for all three route families.

### Requirement 2 — Authentication
- WHEN a request targets a protected API route, THE SYSTEM SHALL validate the bearer JWT against configured issuer, audience, signature and lifetime.
- WHEN a token is missing or invalid, THE SYSTEM SHALL reject the request before proxying it.
- THE SYSTEM SHALL use production OIDC metadata/JWKS configuration and shall not contain production signing secrets in source control.
- THE SYSTEM SHALL support a local-only development authentication profile that is disabled by default outside Development.

### Requirement 3 — Authorization
- WHEN a route requires a role or scope, THE SYSTEM SHALL enforce the configured authorization policy before forwarding.
- THE SYSTEM SHALL define route-level policy configuration rather than embedding business authorization logic in route handlers.
- THE SYSTEM SHALL return 403 for an authenticated principal that lacks required authorization.
- The initial baseline may use one authenticated-access policy for all three service families; finer-grained policies must be configurable.

### Requirement 4 — Trusted identity propagation
- WHEN a request is authenticated, THE SYSTEM SHALL remove caller-supplied reserved identity headers before forwarding.
- THE SYSTEM SHALL set `X-User-Id` from an explicitly configured validated claim.
- THE SYSTEM SHALL set `X-User-Roles` from validated role claims using a documented encoding.
- WHEN the required user identifier claim is absent, THE SYSTEM SHALL reject or omit identity propagation according to an explicit approved policy; it SHALL NOT invent an identifier.
- Backend services SHALL only trust these headers when the request is authenticated as coming from the gateway or arrives over a restricted trusted network.

### Requirement 5 — Rate limiting
- THE SYSTEM SHALL enforce a configurable default limit of 100 requests per identity per 60-second window.
- THE SYSTEM SHALL partition authenticated requests by stable validated user/client identity and anonymous requests by trusted client IP.
- THE SYSTEM SHALL return HTTP 429 when a limit is exceeded.
- THE SYSTEM SHALL expose safe rate-limit telemetry and optionally `Retry-After`.
- The design SHALL document that the in-process limiter is per gateway instance and provide an extension point/decision for distributed enforcement in multi-replica deployments.

### Requirement 6 — Resilience and timeouts
- THE SYSTEM SHALL apply independently configurable timeout and circuit-breaker policies to each backend cluster.
- WHEN a backend repeatedly fails or times out according to configured thresholds, THE SYSTEM SHALL temporarily stop sending requests to that backend while its circuit is open.
- THE SYSTEM SHALL allow requests after the configured recovery/probe period.
- THE SYSTEM SHALL return a controlled 502/503/504-class gateway response as appropriate without exposing internal exception details.
- THE SYSTEM SHALL NOT automatically retry non-idempotent POST/PUT/DELETE requests unless an approved idempotency strategy exists.
- Resilience policies SHALL be observable and testable.

### Requirement 7 — Correlation ID
- WHEN a request reaches the gateway edge, THE SYSTEM SHALL establish a correlation ID before authentication, rate limiting and proxy forwarding.
- THE SYSTEM SHALL accept a supplied ID only from configured trusted ingress sources and only when it matches the configured safe format and maximum length.
- WHEN the ID is absent, invalid, oversized or supplied by an untrusted source, THE SYSTEM SHALL generate a new ID.
- THE SYSTEM SHALL forward the same correlation ID to the backend and include it in gateway logs and gateway-owned error responses.
- Correlation ID SHALL NOT be used as an authentication or authorization mechanism.

### Requirement 8 — Forwarded headers
- THE SYSTEM SHALL forward client address, original scheme and original host using `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host`.
- THE SYSTEM SHALL rely on YARP's supported transforms where possible.
- THE SYSTEM SHALL only trust forwarded metadata from explicitly configured ingress proxies/networks.
- THE SYSTEM SHALL prevent arbitrary external clients from spoofing trusted forwarded metadata.

### Requirement 9 — Observability
- THE SYSTEM SHALL emit structured logs with correlation/trace ID, route/cluster, outcome and duration.
- THE SYSTEM SHALL support OpenTelemetry-compatible distributed tracing and metrics.
- THE SYSTEM SHALL not log secrets, bearer tokens or sensitive request/response bodies.
- THE SYSTEM SHALL provide liveness and readiness endpoints with appropriate information disclosure controls.

### Requirement 10 — Configuration and deployment
- THE SYSTEM SHALL support environment-specific configuration for backend addresses, JWT authority/audience, rate limits, timeouts, circuit-breaker settings and trusted proxies.
- THE SYSTEM SHALL validate required production settings at startup.
- THE SYSTEM SHALL support graceful shutdown and container health checks.
- THE SYSTEM SHALL provide Docker build assets and documented local startup instructions.
- Secrets SHALL be supplied using a secret store or environment injection, never committed configuration.

### Requirement 11 — Maintainability and quality
- THE SYSTEM SHALL use .NET 10, ASP.NET Core and YARP.
- THE SYSTEM SHALL use automated unit and integration tests.
- THE SYSTEM SHALL include security, routing, resilience and rate-limit tests.
- THE SYSTEM SHALL have no database dependencies or domain-layer projects.
- THE SYSTEM SHALL build and test using documented commands.

## 3. Non-functional requirements
- Security: fail closed for protected routes when authentication configuration is invalid.
- Availability: isolate backend failures by cluster.
- Performance: avoid request/response buffering and unnecessary custom middleware.
- Scalability: stateless gateway instances; externalize shared quotas/state if global enforcement is required.
- Operability: configuration, health, logs, traces and metrics support incident diagnosis.
- Compatibility: preserve REST proxy semantics and avoid backend contract changes.

## 4. Assumptions requiring confirmation
1. Gateway listens on port 6000 locally.
2. All three route families require authentication by default.
3. Initial local development can use a development-only test identity provider/token setup.
4. The user identifier claim and role claim names will be configurable (e.g. `sub` and `roles`).
5. The initial 100/minute limiter is a per-identity default, not a contractual production quota.
6. Backend services are independently running and expose the specified base paths.
7. Production ingress topology (direct Internet, Azure Application Gateway, Front Door, Nginx, etc.) is not yet selected.

## 5. Out of scope
- Implementing Books/Persons/Reviews CRUD services.
- Database access, domain logic, business validation and service orchestration.
- API aggregation or GraphQL.
- User login UI or identity-provider administration.
- Distributed rate-limit store implementation unless selected in an architecture decision.
