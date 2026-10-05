-- Platform catalog database is created by POSTGRES_DB=platform.
-- Per-school databases are provisioned by the API at startup / tenant create (SEC-01a).
CREATE EXTENSION IF NOT EXISTS "pgcrypto";
