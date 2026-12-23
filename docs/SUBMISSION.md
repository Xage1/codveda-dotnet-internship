# Codveda .NET Development Internship

**Kenneth Kiarie Muketha** | Remote | 3 December 2026 to 3 January 2027  
Prepared 23 December 2026 | [Source checkpoint](https://github.com/Xage1/codveda-dotnet-internship/tree/c6b338dfebef5e19da686f856f9f14dfdf03cb24) | [Build evidence and run commands](../FINAL_HANDOVER.md)

The archive includes six projects, two per level, with updated documentation. The linked checkpoint identifies the application source. Start with the [project index](../README.md).

## Published project demonstration

[LinkedIn showcase](https://lnkd.in/p/d4rxrTvh) — 4:12, 1920×1080, narrated by Kenneth. The following chapter starts are approximate.

| Time | Project | Observed evidence |
|---|---|---|
| 0:00 | Introduction | Six tasks across three levels |
| 0:21 | [L1 T2 Inventory](../Level-1/Task-2-CSharp-OOP/README.md) | Search, stock update and inventory summary |
| 0:50 | [L1 T3 Transactions](../Level-1/Task-3-Exception-Handling/README.md) | NetCoreDbg watch values, 35,000 → 25,000 → 35,000, RolledBack |
| 1:23 | [L2 T2 EAMS](../Level-2/Task-2-ASPNET-Core/README.md) | Asset inventory, details and financial reporting |
| 1:57 | [L2 T3 Authentication](../Level-2/Task-3-Authentication/README.md) | Sanitized JWT/authorization/refresh checks, Google result and Microsoft limitation |
| 2:34 | [L3 T1 Microservices](../Level-3/Task-1-Microservices/README.md) | Architecture diagram, product lookup, order creation and matching RabbitMQ notification |
| 3:17 | [L3 T2 Concurrency](../Level-3/Task-2-Async-Multithreading/README.md) | Eight passing executable checks |
| 3:39 | Conclusion | Engineering outcomes, verification scope and repository link |

## Authentication evidence for the recording

| Check | Observed result |
|---|---|
| Release build of submitted authentication solution | Passed with zero warnings and errors |
| Local registration and password login | Enabled User, profile accessible, refresh token rotated |
| Local authorization | Admin and reports both returned HTTP 403 |
| Live Google sign-in in an isolated test copy | Callback succeeded. One Google identity linked to the enabled User. The issued JWT allowed profile access and received HTTP 403 for admin. |
| Microsoft Entra | Live verification deferred due to tenant registration and academic verification restrictions. [Simulated OIDC CI](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458523078) covers signed callbacks, PKCE and identity restrictions. |

The Google test used temporary enrollment and a completion handler that hid tokens. The submitted API requires trusted provisioning before sign-in. Keep browser account screens, addresses, raw token responses and terminals containing configuration out of the recording.

## Submission links

- [GitHub repository](https://github.com/Xage1/codveda-dotnet-internship)
- [LinkedIn full demonstration](https://lnkd.in/p/d4rxrTvh)
- [Technical handover and CI evidence](../FINAL_HANDOVER.md)

All six application demonstrations are published. Microsoft live authentication remains deferred; simulated OIDC CI passed. The official Codveda submission form and its acknowledgment are the remaining administrative steps.
