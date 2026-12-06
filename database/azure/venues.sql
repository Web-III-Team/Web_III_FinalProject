-- Azure PostgreSQL service-owned tables; explicit provisioning only. No automatic development seed.
CREATE SCHEMA IF NOT EXISTS venues;

CREATE TABLE IF NOT EXISTS venues.rooms (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name varchar(200) NOT NULL,
    building varchar(200) NOT NULL,
    capacity integer NOT NULL CHECK (capacity > 0),
    CONSTRAINT uq_rooms_name UNIQUE (name)
);

CREATE TABLE IF NOT EXISTS venues.venue_bookings (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    room_id uuid NOT NULL REFERENCES venues.rooms (id),
    event_id uuid NOT NULL,
    starts_at timestamptz NOT NULL,
    ends_at timestamptz NOT NULL,
    expected_attendees integer NOT NULL CHECK (expected_attendees > 0),
    status varchar(20) NOT NULL DEFAULT 'Active' CHECK (status IN ('Active', 'Cancelled')),
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT chk_booking_times CHECK (ends_at > starts_at)
);

CREATE INDEX IF NOT EXISTS idx_venue_bookings_room_status ON venues.venue_bookings (room_id, status);
