# Kiro implementation workflow

## A. Create the workspace
1. Create a new empty folder/repository named `Enterprise.YarpGateway`.
2. Extract this SDD pack into the repository root. The `.kiro` directory must be at the root.
3. Open the root folder in Kiro (not a nested `src` folder).
4. Ensure the repository is initialized in Git and commit the baseline SDD pack.

## B. Configure Kiro
1. Open the Kiro panel.
2. Confirm the steering files appear under Steering. If they do not, restart the workspace/session and check `.kiro/steering`.
3. Confirm both JSON hook files appear in Agent Hooks and are enabled.
4. The hooks use PowerShell 7 (`pwsh`). Install PowerShell 7 or change commands to the shell available on your workstation.
5. Review each hook's command and timeout before enabling it. Hooks execute local commands.

## C. Adopt the supplied spec
The supplied files already contain `requirements.md`, `design.md` and `tasks.md`.
Do not create a Quick Spec over them: Quick Spec can generate a new set without approval gates.
Start a Kiro chat and paste the prompt below. Ask Kiro to review the existing spec and identify gaps; do not let it start implementation.

### Prompt 1 — Spec review only
"Read `.kiro/steering/` and `.kiro/specs/yarp-api-gateway/requirements.md`, `design.md`, and `tasks.md`. Treat them as the proposed baseline. Do not write application code. Review for ambiguity, contradictions, missing acceptance criteria, .NET 10/YARP API compatibility, security gaps and testability. Return a prioritized issue list with file/section references. Do not silently change the files."

## D. Architecture approval gate
Resolve the open assumptions and create ADRs before implementation:
- Identity provider authority, audience, `sub`/user ID claim and role claim mapping.
- Trusted ingress and proxy ranges.
- Backend-to-gateway trust (network isolation, mTLS or service identity).
- Actual YARP outbound resilience extension point and package/API compatibility.
- Global versus per-replica rate limiting.
- Production timeout and circuit-breaker thresholds.

### Prompt 2 — Architecture decision
"Using the approved requirements and design, prepare ADRs 001–006 listed in design.md. Verify current .NET 10 and YARP APIs from official documentation or installed package XML/docs. Clearly distinguish verified APIs from proposed designs. Do not implement code until I approve the ADRs."

## E. Implementation by phase
Use the Kiro spec task view. Execute only a small task group at a time:
1. Phase 1 foundation.
2. Phase 2 routing.
3. Phase 3 identity/correlation.
4. Phase 4 rate limits and resilience.
5. Phase 5 forwarding and telemetry.
6. Phase 6 production readiness.

For each task, ask Kiro to:
- State the requirement IDs being implemented.
- List files it intends to create/change.
- Explain the design choice and security impact.
- Implement only the approved task.
- Add/update tests.
- Run build, formatting and relevant tests.
- Report exact commands and pass/fail evidence.
- Update `tasks.md` only after verification.

### Prompt 3 — Task execution template
"Implement task [TASK ID] only from `.kiro/specs/yarp-api-gateway/tasks.md`. Follow all always-included steering. Before editing, summarize requirement IDs, intended files, implementation plan and risks. Do not expand scope. Add automated tests. Run the relevant tests and build. If an API or package behavior is uncertain, stop and verify it rather than inventing an API. Report changed files, test commands/results, and remaining risks. Mark the task complete only if all checks pass."

## F. Review and verification
After each phase, run a review prompt:
"Review the current diff against the requirements, design and steering. Look for security regressions, incorrect middleware order, untrusted header handling, YARP path duplication, missing tests, hidden business logic, resilience policies that do not actually wrap YARP forwarding, package/API incompatibilities and configuration leaks. Do not modify files until you present findings."

## G. Git discipline
Suggested branches:
- `feature/gateway-foundation`
- `feature/yarp-routing`
- `feature/edge-security`
- `feature/resilience`
- `feature/observability`
- `feature/production-readiness`

Commit approved artifacts and code in small logical commits. Do not commit secrets, local tokens, test certificates or generated build output.
