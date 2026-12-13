BEGIN;
CREATE TABLE auth_users (
    id uuid PRIMARY KEY,
    normalized_email text NOT NULL UNIQUE,
    password_hash text,
    is_enabled boolean NOT NULL DEFAULT true,
    role text NOT NULL DEFAULT 'User' CHECK (role IN ('User', 'Admin')),
    CHECK (length(normalized_email) BETWEEN 1 AND 320)
);
CREATE TABLE auth_external_identities (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES auth_users(id) ON DELETE CASCADE,
    issuer text NOT NULL,
    subject text NOT NULL,
    UNIQUE (issuer, subject),
    CHECK (length(issuer) > 0 AND length(subject) > 0)
);
CREATE TABLE auth_refresh_families (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES auth_users(id) ON DELETE CASCADE,
    expires_at timestamptz NOT NULL,
    revoked_at timestamptz
);
CREATE TABLE auth_refresh_sessions (
    id uuid PRIMARY KEY,
    family_id uuid NOT NULL REFERENCES auth_refresh_families(id) ON DELETE CASCADE,
    digest text NOT NULL UNIQUE CHECK (digest ~ '^[0-9A-F]{64}$'),
    expires_at timestamptz NOT NULL,
    consumed_at timestamptz,
    revoked_at timestamptz
);
CREATE UNIQUE INDEX auth_refresh_one_unconsumed_per_family
    ON auth_refresh_sessions(family_id)
    WHERE consumed_at IS NULL AND revoked_at IS NULL;
CREATE INDEX auth_refresh_families_user ON auth_refresh_families(user_id);
-- Rotation must lock the family row FOR UPDATE before inspecting or changing
-- sessions. Replay must revoke the family and commit before returning failure.
-- The family expiry is an absolute cap on all replacement sessions.
COMMIT;
