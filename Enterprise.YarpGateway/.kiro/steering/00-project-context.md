---
inclusion: always
---
# Project context

You are working on an enterprise-style .NET 10 API Gateway / reverse proxy using Microsoft YARP.

## Business purpose
Provide one secure, observable, resilient ingress for three independently deployed REST services:
- Books: `http://localhost:6001/api/v1/books`
- Persons: `http://localhost:6002/api/v1/persons`
- Reviews: `http://localhost:6003/api/v1/reviews`

The gateway listens on port `6000` in local development.

## System boundary
The gateway performs protocol-level routing and cross-cutting edge concerns only. It must not contain domain business logic, database access, persistence, domain validation, aggregation, orchestration, or complex request/response transformations.

## Working agreement
- Treat `.kiro/specs/yarp-api-gateway/requirements.md` as the approved behavior baseline.
- Treat `design.md` as the approved architecture baseline.
- Treat `tasks.md` as the implementation sequence and update task status only after evidence exists.
- If a requirement conflicts with a design decision, stop and surface the conflict; do not silently choose.
- Ask for approval before changing public contracts, trust boundaries, authentication behavior, dependencies, or deployment topology.
- Keep changes small, reviewable, testable and traceable to a requirement ID.
