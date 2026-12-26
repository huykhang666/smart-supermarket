-- Run against the PostgreSQL database used by the backend.
-- Adds nullable product dates without changing existing values.
BEGIN;

ALTER TABLE public."Product"
    ADD COLUMN IF NOT EXISTS "ExpiryDate" timestamp with time zone,
    ADD COLUMN IF NOT EXISTS "ManufacturingDate" timestamp with time zone;

COMMIT;
