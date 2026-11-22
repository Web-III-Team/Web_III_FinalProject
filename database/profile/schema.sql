-- Profile Service — Supabase PostgreSQL schema
-- Run once in the Supabase SQL Editor. Schema is isolated to 'profile'; no cross-service foreign keys.

CREATE SCHEMA IF NOT EXISTS profile;

CREATE TABLE IF NOT EXISTS profile.profiles (
    user_id             UUID PRIMARY KEY,                 -- Supabase auth user ID (token sub); reference only
    picture_object_key  TEXT NULL,                        -- '{userId}/{guid}.{jpg|png}' in the private bucket
    content_type        VARCHAR(32) NULL CHECK (content_type IN ('image/jpeg', 'image/png')),
    size_bytes          INTEGER NULL CHECK (size_bytes BETWEEN 1 AND 2097152),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT chk_picture_fields_together CHECK (
        (picture_object_key IS NULL AND content_type IS NULL AND size_bytes IS NULL) OR
        (picture_object_key IS NOT NULL AND content_type IS NOT NULL AND size_bytes IS NOT NULL)
    )
);

-- Only the Profile API (service role / direct connection) touches this table; browsers never do.
ALTER TABLE profile.profiles ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "service_role_all_profiles" ON profile.profiles;
CREATE POLICY "service_role_all_profiles"
    ON profile.profiles FOR ALL TO service_role USING (true) WITH CHECK (true);

REVOKE ALL ON profile.profiles FROM anon, authenticated;

-- Private bucket for the images. public = false means no unauthenticated URLs work.
INSERT INTO storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
VALUES ('profile-pictures', 'profile-pictures', false, 2097152, ARRAY['image/jpeg', 'image/png'])
ON CONFLICT (id) DO UPDATE
    SET public = false, file_size_limit = 2097152, allowed_mime_types = ARRAY['image/jpeg', 'image/png'];
