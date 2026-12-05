-- Azure PostgreSQL service-owned tables; explicit provisioning only. No automatic development seed.
CREATE SCHEMA IF NOT EXISTS feedback;

CREATE TABLE IF NOT EXISTS feedback.feedback_submissions (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    event_id uuid NOT NULL,
    attendance_id uuid NOT NULL UNIQUE,
    rating integer NOT NULL CHECK (rating BETWEEN 1 AND 5),
    comment varchar(1000),
    submitted_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_feedback_event ON feedback.feedback_submissions (event_id);
