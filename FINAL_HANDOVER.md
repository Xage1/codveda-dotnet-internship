# Codveda technical handover — updated 23 December 2026 (EAT)

## Verified source
All six selected technical projects are implemented and their automated tests passed on consolidated commit `498a6d043735fc81dc8ff029941b9b708c4e066c` (branch `automation/level3-final-verification`). The original verification combined the accepted EAMS checkpoint, PR #5 authentication, PR #6 multithreading and PR #7 microservices. On 19 December Kenneth authorized consolidation; all three PRs were merged into `feature/level2-asset-management` (tip `48a2a7741507f8531075e4fd3ec4a924506aa8bd`).

The original assignment was recovered from the offer email: [.NET Development Task List](https://drive.google.com/file/d/1H1lAEN-eTuyQe5P4rbzmJUhcVqNFkOvH/view). It requires two tasks per level; the six selected tasks are covered.

## Actual CI verification at the same commit

| Selected task | Evidence |
|---|---|
| Level 1 Task 2 — C# and OOP | [General CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523061): 18/18 service and 18/18 console acceptance tests |
| Level 1 Task 3 — Exception Handling & Debugging | [General CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523061): 24/24 domain, 22/22 infrastructure, 27/27 engine; 28/28 console acceptance |
| Level 2 Task 2 — ASP.NET Core | [EAMS CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523028): disposable PostgreSQL migrations/model consistency, schema constraints, MVC maintenance lifecycle and financial reporting passed. User's earlier local 175 assertions are separate evidence. |
| Level 2 Task 3 — JWT/OAuth/OIDC | [Authentication CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523078): Release, JWT, PostgreSQL persistent authentication, refresh/replay/rate-limit regression plus signed simulated Google/Microsoft callbacks, PKCE, local roles/permissions and unprovisioned identity rejection |
| Level 3 Task 1 — Microservices | [Microservices CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523062): Compose (four apps + RabbitMQ), gateway routing, validation, queued event delivery and failures; disposable kind Kubernetes deployment and queued delivery verified |
| Level 3 Task 2 — Async & Multithreading | [Concurrency CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523081): Release build, five cycles of eight assertions, 40/40 executions |

Five workflows / seven jobs passed at the verified source commit. The final integration retains its application sources and workflows unchanged; only the README and handover documentation are updated.

## Review and local use
- [PR #5](https://github.com/Xage1/codveda-dotnet-internship/pull/5), [PR #6](https://github.com/Xage1/codveda-dotnet-internship/pull/6), [PR #7](https://github.com/Xage1/codveda-dotnet-internship/pull/7) were merged in dependency order. The consolidated branch contains the complete source and preserves the actual merge history. Use the immutable verified commit for demos, e.g. checkout in a separate worktree to preserve local edits. The initial EAMS reconstruction PR #3 is obsolete and was not integrated.
- Read each project README for setup. Inventory and transaction use .NET 9, EAMS/auth .NET 10 and concurrency/microservices .NET 8. PostgreSQL and Docker are required where documented. No production database is needed.
- Interactive debugger evidence and LinkedIn video publication are documented in the final demonstration update below. The official Codveda submission form remains a separate administrative step. Do not claim live demo results from simulated OIDC tests or automated test output. User needs no further coding for these external steps.
- Lab microservices use in-memory orders/receipts, one replica, local broker and no transactional outbox; the Kubernetes lab is not production infrastructure. External identity provisioning is administrator-controlled and Microsoft is tenant-specific.

## Finalization update - 22 December 2026

The finalization worktree used the requested application checkpoint `c6b338dfebef5e19da686f856f9f14dfdf03cb24`. The initial worktree was clean. Local builds and test runs below changed only ignored build output.

### Runtime and freshly repeated local checks

- Windows 11 x64; .NET SDKs 9.0.320 and 10.0.404; .NET runtimes 9.0.22 and 10.0.15. .NET 8 is not installed. The .NET 8 concurrency executable was run with `DOTNET_ROLL_FORWARD=Major`; install/use .NET 8 for a native-target-runtime demonstration.
- A trusted localhost HTTPS development certificate is present. No process was listening on port 7182 at inspection time.
- Inventory: Debug and Release builds passed; 18/18 service checks and 18/18 console acceptance checks passed.
- Transaction processor: Release build and all 73 domain, infrastructure and engine assertions passed; 28/28 console acceptance checks passed.
- Asset Management: Debug and Release builds passed. Its previously recorded isolated PostgreSQL, MVC and 175 repository/business assertions remain historical evidence; they were not repeated during this finalization.
- AuthApi: Release build passed. No provider credentials or AuthApi database/JWT configuration were present, so the live API and live provider callbacks were not run.
- Microservices: Release builds for Catalog, Orders, Notifications and Gateway passed. Compose/Kubernetes CI results above are historical; the local Compose scenario was not started because it controls service lifetimes and volumes in the shared Docker environment.
- Concurrency: Release build and all eight executable assertions passed using major-version runtime roll-forward.

These are local results at the checked-out source. They do not replace the linked CI evidence, prove live OAuth, or establish that a local Docker/Kubernetes demo was run.

### Authentication results - 23 December 2026

The submitted authentication solution built in Release with zero warnings and errors. Registration in a disposable PostgreSQL database created an enabled User. Password login, profile access and refresh rotation passed. Admin and reports returned HTTP 403.

A live Google callback passed in a temporary AuthApi copy. A one-time enrollment flow allowed a previously unlinked identity through the initial lookup and stored the validated issuer and subject at ticket receipt. The completion handler tested the JWT internally. Profile access succeeded and admin returned HTTP 403. The database confirmed one Google link to the enabled User. The temporary host was stopped. This test excluded the original manual provisioning step and JSON completion response. The submitted API retains its original security controls.

Microsoft live verification is deferred due to Entra tenant registration and academic verification restrictions. Microsoft callback coverage remains simulated. See the [recording script](docs/SUBMISSION.md).

### Provider setup for future tests

For a future Google test, configure a web application with this exact redirect URI.

`https://localhost:7182/signin-google`

Configure `ExternalProviders__Google__Enabled=true`, `ExternalProviders__Google__ClientId`, `ExternalProviders__Google__ClientSecret`, `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey` (at least 32 UTF-8 bytes), and `ConnectionStrings__Auth`. Do not put credentials in this repository, screenshots, logs or chat. Use a dedicated disposable authentication database, not an EAMS or other existing database.

The app requests only the OIDC `openid` scope. Select a designated Google test account and complete its interactive provider sign-in/consent. Provisioning is deliberately deny-by-default: an unlinked identity must not receive local tokens. Link only after a trusted OIDC validation confirms the exact issuer and subject, and an authorized person explicitly confirms the intended local `auth_users.id`. Do not use email equality as proof or a linking rule. The local role and permissions remain authoritative.

Microsoft is tenant-specific. When tenant access is available, supply the Entra tenant GUID, app Client ID and a client secret through the same local-only configuration, and register exactly:

`https://localhost:7182/signin-microsoft`

Use the existing tenant-specific authority and `openid` only. Complete sign-in with a test user in that tenant and grant only the consent requested for sign-in. Do not enable multi-tenant or personal Microsoft accounts for this verification. Keep the secret out of source control and evidence.

An initial isolated PostgreSQL startup for a simulated OIDC recheck did not become ready. Microsoft simulated evidence remains the previously linked CI run; do not claim a fresh local Microsoft OIDC pass.

### Demonstration runbook (for reproduction)

1. **Inventory:** from `Level-1/Task-2-CSharp-OOP/EquipmentInventory`, run `dotnet run` for the seeded menu, then `dotnet run -- --verify`. Demonstrate search, category/stock filtering, stock changes and summary.
2. **Transaction processing:** from the task directory, run `dotnet run --project TransactionProcessor/TransactionProcessor.csproj -- --verify-all`. For the required debugging demonstration, use the existing VS Code profile and breakpoints described in that task's README; show the balance before debit, after debit, compensation, and final `RolledBack` state. Do not present the written expected trace as captured debugger evidence.
3. **Asset Management:** use a dedicated disposable PostgreSQL database and follow the task README. Demonstrate asset inventory, allocation/return, maintenance lifecycle, and `/reports/financial`. Never run mutation verification against a development database.
4. **Authentication:** start AuthApi on `https://localhost:7182` only after secure configuration is present. Present the sanitized Google results and the simulated Microsoft CI checks for authorization and unlinked identities. Do not display tokens or secrets in the recording.
5. **Microservices:** use a dedicated Compose project and isolated lab data. Demonstrate Catalog lookup, order creation, order retrieval and asynchronous notification receipt. The outage/consumer-stop verification script stops individual Compose services; run it only against that isolated project. Do not run `docker compose down --volumes` against shared resources.
6. **Concurrency:** run `dotnet run --project Level-3/Task-2-Async-Multithreading/ConcurrencyLab.csproj -c Release`. Demonstrate the deterministic race and synchronization outcomes. Prefer a .NET 8 runtime for a native target-framework demo.

Capture authentic evidence only: terminal/test output, the actual interactive debugger, and sanitized sign-in results. Redact personal account details and never capture credentials, cookies, authorization codes, ID/access/refresh tokens, or database secrets.

### Final demonstration and publication — 23 December 2026

The six authentic screen recordings were edited into a 1920×1080, 25 fps, 4-minute 12-second MP4, narrated by Kenneth. [Published LinkedIn showcase](https://lnkd.in/p/d4rxrTvh). The exact application source for these demonstrations is checkpoint `c6b338dfebef5e19da686f856f9f14dfdf03cb24`.

- Inventory: interactive search and stock update (12 to 17 drill units), followed by the summary.
- Transaction processing: real NetCoreDbg breakpoints and watches; debit reduced 35,000 to 25,000, compensation restored 35,000 and the transaction finished RolledBack.
- Asset Management: actual MVC inventory, asset details and financial reporting.
- Authentication: sanitized local JWT, role authorization, refresh and prior isolated live Google enrollment evidence. Microsoft live verification remains deferred.
- Microservices: on 19 December the isolated Compose deployment started successfully after correcting RabbitMQ Erlang cookie ownership/permissions. Gateway catalog lookup returned 1,250, order quantity two returned total 2,500, and a matching asynchronous notification confirmed delivery. The video shows the API flow; Kubernetes verification remains CI evidence.
- Concurrency: all eight executable checks passed locally using .NET runtime roll-forward in the recorded demo; native .NET 8 execution also passed in the earlier Docker SDK verification.

The LinkedIn post was checked for public accessibility on 23 December. The submitted application source and CI configuration are unchanged by this documentation-only finalization. The manual submission form has not been confirmed at the time of this update.

### Final Codveda submission checklist

- [x] Confirm six selected tasks; two per level.
- [x] Identify application checkpoint and link CI evidence.
- [x] Record the six-project demonstration and actual debugger walkthrough.
- [x] Disclose isolated Google verification and deferred Microsoft live verification.
- [x] Publish the LinkedIn demonstration.
- [ ] Complete Codveda's official submission form and retain the confirmation.
