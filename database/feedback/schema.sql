-- Event Feedback Service — Supabase PostgreSQL schema
-- Run this in the Supabase SQL Editor for your project.
-- Schema is isolated to 'feedback'; no cross-service foreign keys.

CREATE SCHEMA IF NOT EXISTS feedback;

-- ── Feedback Submissions ──────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS feedback.feedback_submissions (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    event_id        UUID NOT NULL,          -- reference only, no FK to events service
    attendance_id   UUID NOT NULL UNIQUE,   -- one submission per attendance record
    rating          INTEGER NOT NULL CHECK (rating BETWEEN 1 AND 5),
    comment         VARCHAR(1000),
    submitted_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_feedback_event
    ON feedback.feedback_submissions (event_id);

-- ── Row Level Security ────────────────────────────────────────────────────────
ALTER TABLE feedback.feedback_submissions ENABLE ROW LEVEL SECURITY;

CREATE POLICY "service_role_all_feedback"
    ON feedback.feedback_submissions FOR ALL TO service_role USING (true) WITH CHECK (true);
