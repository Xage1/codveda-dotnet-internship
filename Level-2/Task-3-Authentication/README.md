# Level 2 Task 3 — Authentication and Authorization

Work in progress. Dedicated ASP.NET Core .NET 10 API, isolated from accepted EAMS.
Original assignment wording still needs retrieval; repository roadmap confirms task title.
Current foundation: strict JWT validation and server-side token issuer, role and permission policies, protected endpoints. No public token issuance endpoint exists yet.

Remaining: persistent user identity, password authentication, refresh rotation/revocation, Google and Microsoft OIDC with secure account linking, integration tests, CI, configuration and live-provider setup documentation.

Set Jwt__Issuer, Jwt__Audience and Jwt__SigningKey through environment or user secrets; use a cryptographically random signing key, never commit it. No default signing key. Build and runtime verification pending.

Base: EAMS consolidation 490921ef788432fa191cca8329d8a0778e0741c2. Target: 15 December 2026.
