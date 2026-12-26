# Migrations

- This directory contains the active SQL Server migrations and model snapshot.
- Previous PostgreSQL migrations are archived under `docs/archive/migrations/PostgreSql` outside the backend project.

Keep provider histories separate. Their generated SQL types and model snapshots differ. New migrations use the SQL Server design-time context.
