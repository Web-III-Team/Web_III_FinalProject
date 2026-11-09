-- Run explicitly as the Feedback schema owner/deployment administrator.
-- Requires CREATE on the database and CREATEROLE for the initial reader role.
-- Repeatable setup for a fresh service, not a migration of incompatible tables.
BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'feedback_reader') THEN
        CREATE ROLE feedback_reader NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE
            NOREPLICATION NOBYPASSRLS;
    END IF;
END $$;

CREATE SCHEMA IF NOT EXISTS feedback;
REVOKE ALL ON SCHEMA feedback FROM PUBLIC;
REVOKE ALL ON SCHEMA feedback FROM feedback_reader;

CREATE TABLE IF NOT EXISTS feedback.submission (
    id uuid PRIMARY KEY CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    event_id uuid NOT NULL CHECK (event_id <> '00000000-0000-0000-0000-000000000000'::uuid),
    attendance_id uuid NOT NULL UNIQUE CHECK (attendance_id <> '00000000-0000-0000-0000-000000000000'::uuid),
    rating integer NOT NULL CHECK (rating BETWEEN 1 AND 5),
    comment text NULL CHECK (char_length(comment) <= 1000),
    submitted_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS ix_submission_event_id ON feedback.submission (event_id);

REVOKE ALL ON ALL TABLES IN SCHEMA feedback FROM PUBLIC, feedback_reader;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA feedback FROM PUBLIC, feedback_reader;
ALTER DEFAULT PRIVILEGES IN SCHEMA feedback REVOKE ALL ON TABLES FROM PUBLIC;
ALTER DEFAULT PRIVILEGES IN SCHEMA feedback REVOKE ALL ON SEQUENCES FROM PUBLIC;

-- Remove common Supabase API-role grants if present; this schema is accessed by SQL only.
DO $$
DECLARE api_role text;
BEGIN
    FOREACH api_role IN ARRAY ARRAY['anon', 'authenticated', 'service_role'] LOOP
        IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = api_role) THEN
            EXECUTE format('REVOKE ALL ON SCHEMA feedback FROM %I', api_role);
            EXECUTE format('REVOKE ALL ON ALL TABLES IN SCHEMA feedback FROM %I', api_role);
            EXECUTE format('REVOKE ALL ON ALL SEQUENCES IN SCHEMA feedback FROM %I', api_role);
            EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA feedback REVOKE ALL ON TABLES FROM %I', api_role);
            EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA feedback REVOKE ALL ON SEQUENCES FROM %I', api_role);
        END IF;
    END LOOP;
END $$;

GRANT USAGE ON SCHEMA feedback TO feedback_reader;
GRANT SELECT ON feedback.submission TO feedback_reader;
COMMIT;
