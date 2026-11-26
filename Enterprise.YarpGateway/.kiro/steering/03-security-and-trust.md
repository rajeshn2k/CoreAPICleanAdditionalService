---
inclusion: always
---
# Security and trust requirements

- Validate JWT signature, issuer, audience, lifetime and configured signing-key/metadata rules.
- Use OIDC discovery/JWKS from the trusted authority in production. Do not hardcode production signing keys.
- Require HTTPS in production; enable HSTS at the externally facing HTTPS boundary where appropriate.
- Do not accept identity headers from clients. Remove inbound `X-User-Id`, `X-User-Roles` and other reserved identity headers, then write values derived from the validated principal.
- Define an explicit claim mapping for user ID and roles. Missing required identity claims must not be converted into invented values.
- Do not treat `X-Forwarded-For`, `X-Forwarded-Proto`, or `X-Forwarded-Host` as trusted unless they came through a configured trusted proxy/ingress.
- Configure ASP.NET Core forwarded-header processing with explicit known proxies/networks when applicable; do not clear trust restrictions indiscriminately in production.
- Correlation IDs are diagnostic identifiers, never authentication credentials.
- Do not log tokens, secrets, authorization headers, API keys or sensitive personal data.
- Apply least privilege, secret management, dependency scanning and security testing.
- Backend services should authenticate the gateway (network isolation, mTLS or service credentials) and reject direct untrusted traffic.
- Return generic gateway errors; do not expose stack traces, internal hostnames or configuration values.
