---
inclusion: auto
name: gateway-operations-standards
description: Use when implementing deployment, health checks, logging, tracing, metrics, configuration, resilience, performance, or operational readiness.
---
# Operations and observability standards

- Emit structured logs with correlation/trace identifiers and route/cluster identifiers where safe.
- Use OpenTelemetry-compatible traces, metrics and logs; propagate W3C trace context.
- Record request duration, outcome, route/cluster, rate-limit rejections, proxy failures and resilience events without high-cardinality or sensitive labels.
- Distinguish liveness from readiness. Readiness should reflect whether the gateway can serve traffic and, if policy requires, whether critical dependencies are reachable.
- Do not make a health endpoint cause a dependency storm.
- Expose metrics and health endpoints only on intended management interfaces or protect them appropriately.
- Configure timeouts, concurrency, connection limits and rate limits from measured SLOs and load tests.
- Use environment-specific configuration and secret stores.
- Provide container health checks, graceful shutdown and termination behavior.
- Document dashboards, alerts, runbooks and failure-mode expectations.
