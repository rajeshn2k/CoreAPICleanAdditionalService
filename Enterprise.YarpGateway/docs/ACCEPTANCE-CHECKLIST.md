# Enterprise gateway acceptance checklist

## Routing
- [ ] Books, Persons and Reviews collection and descendant paths route to the correct service.
- [ ] GET, POST, PUT and DELETE work.
- [ ] Query, body, path, status and relevant headers are preserved.
- [ ] Unmatched routes do not reach a backend.

## Identity and security
- [ ] Missing/invalid/expired/wrong-issuer/wrong-audience tokens are rejected.
- [ ] Authorization failures return 403.
- [ ] Client-supplied `X-User-Id` and `X-User-Roles` are stripped.
- [ ] Validated claims are forwarded with documented encoding.
- [ ] Backends cannot be bypassed by untrusted clients.
- [ ] Production secrets are not in source control.
- [ ] Forwarded headers are accepted only from trusted ingress.

## Traffic and resilience
- [ ] Rate limiting is 100/60 seconds in the approved partition model.
- [ ] 429 behavior is tested.
- [ ] Rate-limit scope across replicas is documented.
- [ ] Timeout demonstrably applies to actual YARP proxy traffic.
- [ ] Circuit breaker demonstrably applies to actual YARP proxy traffic.
- [ ] Breaker state is isolated per backend cluster/destination.
- [ ] No unsafe automatic retries for non-idempotent methods.

## Observability and operations
- [ ] Correlation ID exists before auth/rate limiting and is propagated.
- [ ] W3C trace context propagates.
- [ ] Logs contain no secrets or sensitive payloads.
- [ ] Liveness and readiness are distinct.
- [ ] Docker health check and graceful shutdown work.
- [ ] CI runs build, format, unit and integration tests.
- [ ] Runbooks, dashboards and alert recommendations exist.

## Architecture
- [ ] No domain logic, database calls, persistence or aggregation in gateway.
- [ ] All requirements map to automated tests.
- [ ] ADRs approved.
- [ ] Threat model and production security review signed off.
