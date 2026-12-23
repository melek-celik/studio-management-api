-- 01, 02 ve 03'ten SONRA, Supabase SQL Editor'da bir kez çalıştırın.
-- Salon kontenjanı, üye-oturum kayıtları, aidat tarihleri ve düzenleme yetkileri.
BEGIN;
ALTER TABLE studio.rooms ADD COLUMN capacity integer NOT NULL DEFAULT 10 CHECK (capacity BETWEEN 1 AND 500);

CREATE TABLE studio.session_registrations (
    member_id integer NOT NULL REFERENCES studio.members(id) ON DELETE CASCADE,
    session_id integer NOT NULL REFERENCES studio.sessions(id) ON DELETE CASCADE,
    status text NOT NULL CHECK (status IN ('Registered', 'Waitlisted')),
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (member_id, session_id)
);
CREATE INDEX registrations_session_idx ON studio.session_registrations(session_id);

ALTER TABLE studio.membership_dues ADD COLUMN due_date date, ADD COLUMN paid_at date;
UPDATE studio.membership_dues SET due_date = to_date(period || '-01', 'YYYY-MM-DD');
UPDATE studio.membership_dues SET paid_at = (now() AT TIME ZONE 'Europe/Istanbul')::date WHERE is_paid;
-- Rapor sorguları için indeksler
CREATE INDEX dues_paid_at_idx ON studio.membership_dues(paid_at) WHERE is_paid;
CREATE INDEX dues_pending_idx ON studio.membership_dues(due_date) WHERE NOT is_paid;

GRANT UPDATE (name, capacity) ON studio.rooms TO studio_backend;
GRANT UPDATE (name) ON studio.trainers, studio.lesson_types TO studio_backend;
GRANT SELECT, INSERT, DELETE ON studio.session_registrations TO studio_backend;
GRANT UPDATE (status) ON studio.session_registrations TO studio_backend;
ALTER TABLE studio.session_registrations ENABLE ROW LEVEL SECURITY;
ALTER TABLE studio.session_registrations FORCE ROW LEVEL SECURITY;
CREATE POLICY backend_access ON studio.session_registrations FOR ALL TO studio_backend USING (true) WITH CHECK (true);
DO $$
DECLARE api_role text;
BEGIN
    FOREACH api_role IN ARRAY ARRAY['anon','authenticated','service_role'] LOOP
        IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = api_role) THEN
            EXECUTE format('REVOKE ALL ON studio.session_registrations FROM %I', api_role);
        END IF;
    END LOOP;
END $$;
COMMIT;
