-- Venue Booking Service — Supabase PostgreSQL schema
-- Run this in the Supabase SQL Editor for your project.
-- Schema is isolated to 'venues'; no cross-service foreign keys.

CREATE SCHEMA IF NOT EXISTS venues;

-- ── Rooms ────────────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS venues.rooms (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name        VARCHAR(200) NOT NULL,
    building    VARCHAR(200) NOT NULL,
    capacity    INTEGER NOT NULL CHECK (capacity > 0),
    CONSTRAINT uq_rooms_name UNIQUE (name)
);

-- ── Venue Bookings ────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS venues.venue_bookings (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    room_id             UUID NOT NULL REFERENCES venues.rooms(id),
    event_id            UUID NOT NULL,          -- reference only, no FK to events service
    starts_at           TIMESTAMPTZ NOT NULL,
    ends_at             TIMESTAMPTZ NOT NULL,
    expected_attendees  INTEGER NOT NULL CHECK (expected_attendees > 0),
    status              VARCHAR(20) NOT NULL DEFAULT 'Active'
                            CHECK (status IN ('Active', 'Cancelled')),
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT chk_booking_times CHECK (ends_at > starts_at)
);

CREATE INDEX IF NOT EXISTS idx_venue_bookings_room_status
    ON venues.venue_bookings (room_id, status);

-- ── Row Level Security ────────────────────────────────────────────────────────
ALTER TABLE venues.rooms          ENABLE ROW LEVEL SECURITY;
ALTER TABLE venues.venue_bookings ENABLE ROW LEVEL SECURITY;

-- Allow the service role (backend API) full access; deny anon direct DB access
CREATE POLICY "service_role_all_rooms"
    ON venues.rooms FOR ALL TO service_role USING (true) WITH CHECK (true);

CREATE POLICY "service_role_all_bookings"
    ON venues.venue_bookings FOR ALL TO service_role USING (true) WITH CHECK (true);

-- ── Seed Data ─────────────────────────────────────────────────────────────────
INSERT INTO venues.rooms (id, name, building, capacity) VALUES
    ('aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa', 'Room 101', 'Herzberg', 30),
    ('bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb', 'Room 202', 'Herzberg', 60),
    ('cccccccc-cccc-4ccc-8ccc-cccccccccccc', 'Auditorium A', 'Stewart Hall', 200)
ON CONFLICT DO NOTHING;
