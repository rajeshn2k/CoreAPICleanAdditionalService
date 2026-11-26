# Design — Enterprise .NET 10 YARP API Gateway

## 1. Architecture summary
A single ASP.NET Core 10 application hosts YARP. ASP.NET Core middleware handles edge concerns; YARP handles route matching and reverse proxying. Backend services remain independent.

```mermaid
flowchart TD
    C[External Client] --> E[Trusted Ingress / TLS]
    E --> G[.NET 10 YARP Gateway :6000]
    G --> CID[Correlation ID]
    CID --> AUTH[JWT Authentication]
    AUTH --> POL[Authorization]
    POL --> RL[Rate Limiting]
    RL --> RP[YARP Route + Cluster]
    RP --> B[Books API :6001]
    RP --> P[Persons API :6002]
    RP --> R[Reviews API :6003]
    G -.-> OBS[OpenTelemetry / Logs / Metrics]
```

## 2. Project structure
Recommended initial solution:

```text
Enterprise.YarpGateway/
├── Enterprise.YarpGateway.sln
├── src/
│   └── Gateway/
│       ├── Gateway.csproj
│       ├── Program.cs
│       ├── Configuration/
│       │   ├── GatewayOptions.cs
│       │   └── ProxyOptionsValidator.cs
│       ├── Middleware/
│       │   ├── CorrelationIdMiddleware.cs
│       │   └── IdentityHeaderTransform.cs
│       ├── Extensions/
│       │   ├── AuthenticationExtensions.cs
│       │   ├── RateLimitingExtensions.cs
│       │   ├── ResilienceExtensions.cs
│       │   └── ObservabilityExtensions.cs
│       ├── Health/
│       └── appsettings.json
├── tests/
│   ├── Gateway.UnitTests/
│   └── Gateway.IntegrationTests/
├── deploy/
│   └── Dockerfile
├── scripts/
└── README.md
```

Do not create Domain, Infrastructure/Database, Repository or business-service layers for this gateway.

## 3. Technology and package strategy
- Target framework: `net10.0`.
- Proxy: `Yarp.ReverseProxy`.
- Authentication: `Microsoft.AspNetCore.Authentication.JwtBearer`.
- Resilience: prefer supported .NET resilience APIs / `Microsoft.Extensions.Http.Resilience` only for gateway-owned HttpClient calls. Do not assume this automatically wraps YARP's proxy transport.
- For YARP outbound proxy resilience, select and implement a supported YARP-compatible proxy pipeline/`IForwarderHttpClientFactory` strategy or another verified YARP extension point. Validate exact APIs against the selected YARP version. Do not create a misleading `AddStandardResilienceHandler` on an unrelated HttpClient and claim it protects YARP.
- Rate limiting: ASP.NET Core rate-limiting middleware with route policy association.
- Telemetry: OpenTelemetry packages compatible with .NET 10.
- Health: ASP.NET Core health checks.
- Tests: xUnit, `Microsoft.AspNetCore.Mvc.Testing`, and controlled in-process fake backend endpoints.

Pin package versions centrally after checking current stable releases and compatibility. Do not invent versions.

## 4. Request pipeline and ordering
Recommended logical order (verify exact endpoint-routing integration when coding):
1. Exception handling / gateway-owned ProblemDetails.
2. Forwarded-header processing only for explicitly trusted upstream proxies.
3. Establish correlation ID at the earliest application-controlled edge.
4. HTTPS redirection/HSTS as appropriate to deployment topology.
5. Routing.
6. Authentication.
7. Authorization.
8. Rate limiter.
9. Map health endpoints and YARP proxy endpoints.

Important: Correlation middleware must run before authentication/rate limiting so rejected requests are also traceable. Forwarded-header processing must not trust arbitrary Internet clients. Ensure rate limiting runs after authentication if it partitions on validated identity. Confirm middleware ordering against ASP.NET Core endpoint behavior and test it.

## 5. YARP route and cluster configuration
Define three routes and three clusters in configuration:
- `books-route` -> `books-cluster`
- `persons-route` -> `persons-cluster`
- `reviews-route` -> `reviews-cluster`

Each route should match both the collection path and descendant paths. Preserve the original path and query string. Use explicit route authorization metadata/policies where supported by the selected YARP configuration model; otherwise apply a gateway-wide authenticated policy to the proxy endpoint and test it.

Local destination addresses:
- Books: `http://localhost:6001/`
- Persons: `http://localhost:6002/`
- Reviews: `http://localhost:6003/`

Because the incoming path already contains `/api/v1/books`, `/api/v1/persons`, or `/api/v1/reviews`, cluster destination base addresses should be host roots unless an intentional path transform is designed. This avoids duplicating the path segment.

Configure `X-Forwarded` transforms for `For`, `Proto`, and `Host`; review default YARP transform behavior and ensure trusted ingress semantics.

## 6. Authentication and identity transforms
- Use JWT bearer validation against configured `Authority` and `Audience`.
- Validate issuer, audience, signing key and lifetime.
- Map claims explicitly: user ID claim setting; role claim setting.
- A custom YARP request transform (or equivalent supported transform) removes reserved incoming identity headers and adds values from `HttpContext.User`.
- Do not forward bearer tokens by default. Decide whether backend service authentication is mTLS, workload identity, OAuth2 client credentials, or network isolation plus gateway identity.
- Backend must verify gateway caller identity before trusting `X-User-*`.

## 7. Rate limiting
Initial local policy: fixed window, 100 permits, 60 seconds, queue limit 0. Partition by validated stable user/client key; fallback to remote IP only after trusted forwarded-header processing. Do not partition by arbitrary untrusted `X-Forwarded-For` text.

In multi-instance production, in-memory counters are not globally coordinated. Record an ADR before production choosing one:
A. Distributed rate-limit store / gateway platform enforcement.
B. Explicit per-replica quota with total capacity calculated from replica count.
C. Managed edge/API management service enforcing global quotas.

## 8. Circuit breaker and timeout — design gate
YARP's standard proxy pipeline is not automatically protected by registering a standard resilience handler on an unrelated `HttpClient`. The implementation must use a verified YARP extension point or supported proxy pipeline integration.

Before coding, create an ADR that documents:
- chosen YARP version and extensibility API;
- timeout scope (overall request and/or per attempt);
- breaker partition key (cluster/destination);
- failure and sampling thresholds;
- open duration and half-open probe behavior;
- cancellation behavior;
- response mapping (504 timeout, 503 open circuit, 502 connection failure);
- retry policy (disabled by default for non-idempotent methods);
- observability and tests.

Do not claim production-ready circuit breaking until the actual proxy transport is covered by integration tests.

## 9. Correlation ID
- Header name default: `X-Correlation-ID`.
- Use a safe allowlist format (for example 1–128 ASCII letters, digits, hyphen and underscore).
- Trust caller-provided IDs only from configured trusted ingress ranges/identity; direct public requests get a newly generated ID even if they supply one.
- Return the ID in gateway-owned responses and propagate it downstream.
- Do not use correlation ID as a substitute for W3C `traceparent`; support both and correlate them.

## 10. Error behavior
- 401: missing/invalid token.
- 403: authenticated but not authorized.
- 404: no gateway route.
- 429: rate limit exceeded.
- 502: downstream connection/proxy failure.
- 503: circuit open or no healthy destination.
- 504: configured proxy timeout.
Use safe ProblemDetails for gateway-generated errors. Preserve genuine downstream response semantics.

## 11. Health and telemetry
- `/health/live`: process liveness.
- `/health/ready`: readiness; do not require every optional backend to be healthy unless operational policy says so.
- Metrics: request count/duration, proxy outcome, cluster/destination health, rate-limit rejection, breaker state, timeout count.
- Traces: W3C trace context propagation and correlation ID.
- Avoid high-cardinality labels (user ID, raw URL, correlation ID).

## 12. Configuration model
Use appsettings for non-secret local defaults and environment variables / secret store for deployment values:
- `ReverseProxy:Routes`, `ReverseProxy:Clusters`
- `Authentication:Authority`, `Authentication:Audience`, claim mapping
- `RateLimiting:PermitLimit`, `RateLimiting:WindowSeconds`
- `Resilience:Clusters:*` (custom options consumed by verified YARP integration)
- `Correlation:HeaderName`, `Correlation:TrustedIngress`
- `ForwardedHeaders:KnownProxies`, `ForwardedHeaders:KnownNetworks`
- OpenTelemetry exporter endpoint and service identity

Validate production configuration on startup. Never place production secrets in committed JSON.

## 13. Security threat model
Threats and mitigations:
- Header spoofing: strip and overwrite reserved identity headers; trust forwarded headers only from known ingress.
- Token forgery/replay: standard JWT validation, TLS, short-lived tokens and issuer-side controls.
- Direct backend bypass: network isolation and backend service authentication.
- Resource exhaustion: rate limits, request-size limits, concurrency limits, timeouts.
- Information disclosure: safe errors and secret-free logs.
- Dependency compromise: package pinning, scanning, SBOM and reviewed updates.

## 14. Testing strategy
Unit:
- correlation ID validator and trust decision;
- identity claim mapping;
- rate-limit partition-key selection;
- configuration validation.

Integration:
- all three route families and all CRUD verbs;
- query/body/path preservation;
- downstream status/header propagation;
- JWT 401/403 and successful claims propagation;
- spoofed identity-header removal;
- rate limit 429;
- timeout, breaker open/recovery and backend failure;
- forwarded-header trusted/untrusted behavior;
- correlation ID propagation and error response.

Operational:
- Docker startup, readiness/liveness, graceful shutdown;
- load test with realistic payloads and concurrency;
- verify no body buffering and bounded resource use.

## 15. Architecture decision records required
- ADR-001: Authentication authority, token audiences and claims.
- ADR-002: Backend trust model (network isolation, mTLS or workload identity).
- ADR-003: YARP proxy transport resilience extension and breaker behavior.
- ADR-004: Distributed/global rate-limit strategy.
- ADR-005: Ingress topology and forwarded-header trust.
- ADR-006: Telemetry exporter and retention/privacy.
