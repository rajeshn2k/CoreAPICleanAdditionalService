
# Kiro SDD – Initial Architecture Review

Act as a Principal .NET Architect and Enterprise
Observability Engineer.

We are implementing an enterprise-grade EF Core 10
Observability and Performance Monitoring Framework
for an existing .NET 10 ASP.NET Core Web API.

Follow Specification-Driven Development.

First, inspect the existing solution, projects,
DbContext implementations, database provider,
dependency injection configuration and EF Core packages.

Read all files under:

.kiro/steering/
.kiro/specs/efcore-observability/

IMPORTANT:

Do not immediately generate implementation code.

Perform the following activities:

1. Review requirements.md.
2. Review design.md.
3. Review tasks.md.
4. Identify missing functional requirements.
5. Identify architectural inconsistencies.
6. Verify all proposed interception APIs against
   the installed EF Core 10 version.
7. Identify thread-safety and interceptor lifetime risks.
8. Identify telemetry overhead risks.
9. Identify duplicate OpenTelemetry instrumentation risks.
10. Identify missing test scenarios.
11. Verify compatibility with the existing API architecture.

Produce:

- Requirements review report.
- Architecture review report.
- Component dependency diagram.
- Interceptor lifecycle diagram.
- Telemetry collection flow.
- Missing requirements list.
- Recommended specification changes.
- Implementation dependency graph.

Do not modify existing business logic.

Do not modify database schemas.

Do not change existing API behavior.

Do not start implementation until the specification
review is complete and the architecture is approved.
