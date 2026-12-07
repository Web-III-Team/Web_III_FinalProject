-- Local PostgreSQL counterpart of database/venues/schema.sql.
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

INSERT INTO venues.rooms (id, name, building, capacity) VALUES
    ('aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa', 'Room 101', 'Herzberg', 30),
    ('bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb', 'Room 202', 'Herzberg', 60),
    ('cccccccc-cccc-4ccc-8ccc-cccccccccccc', 'Auditorium A', 'Stewart Hall', 200)
ON CONFLICT DO NOTHING;
