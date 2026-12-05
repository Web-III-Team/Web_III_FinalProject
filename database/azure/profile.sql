-- Azure PostgreSQL service-owned tables; explicit provisioning only. No automatic development seed.
CREATE SCHEMA IF NOT EXISTS profile;

CREATE TABLE IF NOT EXISTS profile.profiles (
    user_id uuid PRIMARY KEY,
    picture_object_key text,
    content_type varchar(32) CHECK (content_type IN ('image/jpeg', 'image/png')),
    size_bytes integer CHECK (size_bytes BETWEEN 1 AND 2097152),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT chk_picture_fields_together CHECK (
        (picture_object_key IS NULL AND content_type IS NULL AND size_bytes IS NULL)
        OR (picture_object_key IS NOT NULL AND content_type IS NOT NULL AND size_bytes IS NOT NULL)
    )
);
