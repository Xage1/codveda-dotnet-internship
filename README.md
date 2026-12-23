# Codveda Technologies - .NET Development Internship

A collection of practical .NET software engineering projects
developed during my internship at Codveda Technologies.

## Internship Details

- Developer: Kenneth Kiarie Muketha
- Position: .NET Development Intern
- Start Date: 3 December 2026
- Final Submission: 3 January 2027
- Development Mode: Remote
- IDE: Visual Studio Code

## Internship Roadmap

| Level | Task | Project | Status |
|-------|------|---------|--------|
| 1 | Task 2 | Equipment Inventory Manager | Implemented; verified and demonstrated |
| 1 | Task 3 | Exception Handling and Debugging | Implemented; Release and Debug CI verified; interactive NetCoreDbg walkthrough recorded |
| 2 | Task 2 | ASP.NET Core Web Development | Accepted; local and consolidated CI passed |
| 2 | Task 3 | Authentication and Authorization | Implemented; PR #5 merged; simulated OIDC CI passed; Google verified in a local harness, Microsoft live test deferred |
| 3 | Task 1 | Microservices Architecture | Implemented; PR #7 merged; Compose and Kubernetes CI passed |
| 3 | Task 2 | Async Programming and Multithreading | Implemented; PR #6 merged; repeated concurrency CI passed |

## Completed Development

### Level 1 - Task 2: C# and OOP

[Equipment Inventory Manager](./Level-1/Task-2-CSharp-OOP/README.md)

A modular inventory management application demonstrating
encapsulation, inheritance, polymorphism, abstraction,
interfaces, dependency injection and exception handling.

Verification results:

- Service tests: 18/18
- Console acceptance tests: 18/18
- Total passed: 36/36

## Technology Roadmap

- C#
- .NET
- ASP.NET Core
- Entity Framework Core
- PostgreSQL
- Serilog
- JWT Authentication
- Docker
- Microservices
- Asynchronous Programming

## Author

Kenneth Kiarie Muketha

Backend Developer | Energy Engineering

## EAMS Verification Milestone

- 175/175 EAMS repository and business integration assertions passed.
- PostgreSQL schema constraint verification passed.
- MVC maintenance and financial reporting integration passed.
- Local runtime acceptance complete.
- Consolidated feature-branch CI passed (run 48952542386).

## Requirements and handover

The [original .NET Development Task List](https://drive.google.com/file/d/1H1lAEN-eTuyQe5P4rbzmJUhcVqNFkOvH/view) was recovered from Codveda's offer-email task-list link. It requires two selected tasks per level. This repository implements the six selections below; no Azure or desktop GUI task is needed for these selections.

| Selected task | Implementation / evidence | Demonstration / verification evidence |
|---|---|---|
| L1 T2: C# / OOP | EquipmentInventory abstract base and derived models, private-set properties, access modifiers, constructors, interfaces, inventory service; 36 local checks reported in task README | [Published demonstration](https://lnkd.in/p/d4rxrTvh) |
| L1 T3: Exception handling and debugging | Resilient TransactionProcessor, domain exceptions, try/catch/finally, Serilog, breakpoint/watch walkthrough; [Release and Debug CI passed](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50457661583) | Recorded NetCoreDbg breakpoints, watch values, compensation and RolledBack state |
| L2 T2: ASP.NET Core | EAMS MVC controllers/models/Razor views, DI and middleware; [accepted checkpoint CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/48952542386), 175 local repo/business assertions | [Published demonstration](https://lnkd.in/p/d4rxrTvh) |
| L2 T3: Authentication & authorization | .NET 10 JWT, role and claim policies, OAuth/OIDC Google and tenant-specific Microsoft, PostgreSQL identities, refresh rotation; [PR #5](https://github.com/Xage1/codveda-dotnet-internship/pull/5) | [Simulated OIDC CI passed at dfd3856](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458146151); Google callback verified locally, Microsoft coverage simulated |
| L3 T1: Microservices | Catalog, Orders, Notifications, Gateway, Compose/Kubernetes DNS discovery, RabbitMQ, Docker, Kubernetes manifests; [Compose integration CI passed](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50457661659); [PR #7](https://github.com/Xage1/codveda-dotnet-internship/pull/7) | [Disposable kind cluster CI passed](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50457961737); [published demonstration](https://lnkd.in/p/d4rxrTvh) |
| L3 T2: Asynchronous programming / multithreading | Task.WhenAll/async-await, TPL/Parallel.For, ThreadPool, BackgroundWorker, deterministic lost update, atomic increments and bounded deadlock detection/cancellation and ordered prevention; [40 assertion executions passed](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50423339448); [PR #6](https://github.com/Xage1/codveda-dotnet-internship/pull/6) | [Published demonstration](https://lnkd.in/p/d4rxrTvh) |

On 19 December 2026, Kenneth authorized the final consolidation. PRs #5, #6 and #7 were merged in dependency order into the accepted EAMS branch. The final integration retains the exact application source and CI configuration verified at `498a6d043735fc81dc8ff029941b9b708c4e066c`; see [FINAL_HANDOVER.md](FINAL_HANDOVER.md) for results. The older exploratory EAMS reconstruction (PR #3) is superseded by the accepted EAMS implementation. The interactive NetCoreDbg walkthrough and six-project video are complete; the LinkedIn video was published on 23 December. The official Codveda submission form is a separate administrative step. Do not characterize simulated OIDC as live sign-in or in-memory lab stores as durable production infrastructure.

## Finalization status - 23 December 2026

The current checkout is checkpoint `c6b338dfebef5e19da686f856f9f14dfdf03cb24`. Fresh local verification and the remaining account-dependent gates are documented in [FINAL_HANDOVER.md](FINAL_HANDOVER.md), including the exact Google and Microsoft redirect URIs, safe identity-linking rules, six-project demo runbook and Codveda submission checklist. Google sign-in passed in an isolated test copy. Microsoft live verification is deferred due to Entra tenant registration and academic verification restrictions. See the [submission brief and video chapters](docs/SUBMISSION.md).

## Published project showcase

[Watch the 4-minute 12-second LinkedIn demonstration](https://lnkd.in/p/d4rxrTvh) — covers all six selected projects, with original narration, authentic application output, the debugger walkthrough and the OAuth verification limitations. The final documentation update does not modify the application source or CI configuration.
