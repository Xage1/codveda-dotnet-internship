# Level 2 Task 3 — Authentication and Authorization

Isolated ASP.NET Core .NET 10 API with PostgreSQL 17. EAMS remains unchanged. Original assignment requirements were confirmed against Codveda's official task list.

## Local setup

Use a dedicated disposable authentication database, not the EAMS database. Apply AuthApi/Persistence/schema.sql once to an empty database using psql with ON_ERROR_STOP enabled. From AuthApi run dotnet restore, dotnet build -c Release and dotnet run. Configure ConnectionStrings__Auth, Jwt__Issuer, Jwt__Audience and Jwt__SigningKey through environment variables or a secure configuration provider. Use a cryptographically random signing key of at least 32 bytes; never commit credentials. Use HTTPS for browser authentication.

## API

- POST /api/auth/register: JSON email and password (12–256 characters); accepted response does not reveal duplicate accounts. Registration grants User only.
- POST /api/auth/login: JSON email and password; returns accessToken, refreshToken and tokenType.
- POST /api/auth/refresh: JSON refreshToken; rotates the token. Replay revokes the token family.
- GET /api/me: Bearer access token required.
- GET /api/admin: Admin role required.
- GET /api/reports: reports.read permission required.
- GET /health: basic process health, not database readiness.

Roles and permissions originate from the local database, not caller input. Existing access tokens remain valid until expiry even if the account is subsequently disabled.

## Google and Microsoft OIDC

Providers are disabled by default. Set ExternalProviders__Google__Enabled=true, ExternalProviders__Google__ClientId and ExternalProviders__Google__ClientSecret to enable Google. For Microsoft use the corresponding Microsoft keys and ExternalProviders__Microsoft__TenantId (a specific nonempty tenant GUID). Register exact HTTPS redirect URIs ending in /signin-google and /signin-microsoft respectively. Start a browser flow at /api/auth/external/Google or /api/auth/external/Microsoft. The middleware validates the provider response using authorization code flow with PKCE; the completion endpoint exchanges the short-lived external cookie for local tokens. Do not log token responses.

External identities must be provisioned by a trusted database administrator using the exact validated issuer and subject obtained through a trusted identity verification process. Never link by email alone or accept an unverified subject from a user. For Google the configured authority is https://accounts.google.com; for Microsoft the issuer is tenant-specific. Confirm the exact issuer in the validated provider token before provisioning.

The following parameterized SQL illustrates the administrative operation (bind all parameters using a trusted database client; do not paste untrusted strings into SQL):

```sql
INSERT INTO auth_external_identities (id, user_id, issuer, subject)
SELECT $1, id, $3, $4 FROM auth_users
WHERE id = $2 AND is_enabled;
```

Bind a new UUID, the independently verified local account UUID, validated issuer and validated subject. Verify exactly one row was inserted. The unique issuer/subject constraint rejects duplicate links. No automatic account linking or public provisioning endpoint is implemented. Microsoft multi-tenant and personal-account support are not implemented.

## Verification

GitHub Actions builds Release and runs verify-auth.sh and verify-persistence.sh against an ephemeral PostgreSQL instance. Earlier successful PR run: https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50189922804 at commit 5307e86e7dcba2047d437d9d21c2be90ac1901af (2026-12-18). Includes disabled-account and disabled-provider rejection checks. Earlier simulated OIDC callbacks passed CI at dfd3856. Real provider credentials and registration are external prerequisites. Do not interpret the passing CI as proof of live provider authentication.

Base EAMS checkpoint: 490921ef788432fa191cca8329d8a0778e0741c2.

The CI workflow now also builds and runs `OidcVerification`, a test-host-only harness with simulated Google and Microsoft metadata, RSA-signed ID tokens and PKCE token exchange. It checks successful callback, local token issuance, issuer-specific account linkage, local role/permission enforcement (not provider roles), and rejection of unprovisioned identities. It uses the existing disposable CI database after the persistence tests; it cannot prove live provider sign-in. The harness passed [CI run 50458146151](https://github.com/Xage1/codveda-dotnet-internship/actions/runs/50458146151) at dfd3856.

At finalization checkpoint `c6b338dfebef5e19da686f856f9f14dfdf03cb24`, AuthApi Release compilation passed locally. On 23 December 2026 a live Google callback, JWT profile access and admin denial passed in a temporary copy with one-time enrollment and a sanitized completion handler. The submitted API requires prior trusted provisioning. Microsoft live verification is deferred due to Entra tenant registration and academic verification restrictions. Microsoft callback evidence is simulated only. Use the exact localhost redirect URIs, least-privilege scope and explicit administrator-controlled identity-link procedure in [FINAL_HANDOVER.md](../../FINAL_HANDOVER.md). Do not link identities by email or represent simulated OIDC CI as live authentication.
