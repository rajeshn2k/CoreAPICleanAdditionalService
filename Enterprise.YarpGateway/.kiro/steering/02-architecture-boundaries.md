---
inclusion: always
---
# Architecture boundaries

## Gateway owns
- Route matching and forwarding through YARP.
- Authentication token validation and gateway authorization.
- Removing untrusted inbound identity headers and adding validated identity claims.
- Rate limiting and request-size / concurrency protections.
- Correlation ID creation, validation and propagation.
- Forwarded-header transforms and trusted-proxy configuration.
- Per-cluster timeout and circuit-breaker policies.
- Health endpoints, telemetry, structured logs and operational configuration.

## Gateway must not own
- Books, Persons or Reviews domain rules.
- CRUD persistence, repositories, Entity Framework, SQL access or database credentials.
- Business validation or domain-specific status mapping.
- Cross-service aggregation, sagas, workflows or business orchestration.
- General-purpose request/response body buffering or transformation.
- User identity authority: JWT validation is performed against the configured trusted issuer.

## Design rules
- Use YARP's configuration-driven routes and clusters.
- Preserve HTTP method, path, query, body, status code and relevant response headers.
- Keep policies independently configurable per route/cluster.
- Do not expose management/configuration endpoints publicly.
- Health endpoints must not disclose internal topology or secrets.
- Backend services must be network-restricted to trusted callers and must not trust identity headers from arbitrary clients.
