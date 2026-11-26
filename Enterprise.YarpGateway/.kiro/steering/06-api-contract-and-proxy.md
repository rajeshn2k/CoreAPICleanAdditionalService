---
inclusion: fileMatch
fileMatchPattern: ["**/*.cs", "**/*.json", "**/*.yml", "**/*.yaml"]
---
# Proxy and API contract standards

## Routes
- `GET|POST|PUT|DELETE /api/v1/books` and `/api/v1/books/{**catch-all}` -> Books cluster.
- `GET|POST|PUT|DELETE /api/v1/persons` and `/api/v1/persons/{**catch-all}` -> Persons cluster.
- `GET|POST|PUT|DELETE /api/v1/reviews` and `/api/v1/reviews/{**catch-all}` -> Reviews cluster.
- Do not restrict methods in a way that prevents future HEAD/OPTIONS behavior unless the approved API contract requires it.
- Preserve path and query string. Do not add a path prefix twice.

## Headers
- Preserve YARP's standard `X-Forwarded-For`, `X-Forwarded-Proto`, and `X-Forwarded-Host` behavior, subject to trusted ingress configuration.
- Create/validate a correlation ID at the gateway edge and forward it consistently.
- Strip caller-provided reserved identity headers and set `X-User-Id` and `X-User-Roles` only from validated claims.
- Never forward the caller's Authorization header to a backend by default unless an explicit token-forwarding design is approved. Prefer gateway-to-backend service identity where needed.

## Proxy semantics
- Do not buffer request/response bodies without an approved, measured requirement.
- Do not swallow downstream status codes or headers.
- Do not convert downstream failures into misleading 200 responses.
- Ensure cancellation and client disconnects are propagated.
