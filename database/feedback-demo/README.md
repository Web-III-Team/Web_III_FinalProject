# Feedback PostgreSQL setup

**Deferred scope:** issue #1 was revised with user approval on 2026-10-08 to a
development-only sample-data demonstration. This database work is preserved for
future use. Live integration, permissions, TLS, and database-unavailable HTTP
verification are not required to complete the revised issue and are not claimed
as passed. Sample data is an explicitly selected demo source, never a database
failure fallback. The instructions below remain for the deferred database work.

The PostgreSQL repository and setup scripts are implemented. They are not
wired into the API: the implemented HTTP endpoint and Swagger use only the
explicitly enabled Development sample repository. Database registration remains
deferred. No code runs schema setup or development seeding
on API startup. This does not complete Milestone 1 or any other service.

## Owner setup and runtime permissions

1. Use the Feedback service's Supabase PostgreSQL database. Connect as a trusted
   deployment administrator/schema owner, using a SQL client with validated TLS.
   Run `schema.sql` explicitly. Initial setup requires database CREATE and
   CREATEROLE; do not give those privileges to the runtime login.
2. The script creates the `feedback` schema, `feedback.submission`, an event-ID
   index, and the `feedback_reader` NOLOGIN role. It grants that role only schema
   USAGE and table SELECT. It revokes public and common Supabase API-role access
   within Feedback. The table includes UUIDs, required fields, rating 1–5,
   globally unique attendance IDs, an optional comment of at most 1000 characters,
   and `timestamptz` for UTC instants. It has no cross-service foreign keys.
3. Provision a new, dedicated runtime login through your database administrator.
   It must not own objects or inherit administrator/other service roles. For example,
   run the following as an administrator, then set its password using your SQL
   client's secure password prompt (`\password feedback_app` in psql):

   ```sql
   CREATE ROLE feedback_app LOGIN INHERIT NOSUPERUSER NOCREATEDB NOCREATEROLE
       NOREPLICATION NOBYPASSRLS;
   GRANT feedback_reader TO feedback_app;
   -- If PUBLIC CONNECT is revoked, grant CONNECT on your actual database to feedback_app.
   ```

   No passwords belong in these scripts. Do not use the Supabase administrator
   login as the application's login. Keep `feedback` out of Supabase's exposed
   Data API schemas. Other service owners must also revoke PUBLIC access to their
   schemas/tables; PostgreSQL role grants are additive, so a Feedback-only grant
   cannot override access granted elsewhere through PUBLIC or another role.
4. Re-run `schema.sql` with the same owner to repeat setup. It preserves rows;
   it is not a migration tool for pre-existing incompatible table definitions.
   Default-privilege changes apply to that executing owner. Future migrations
   must maintain this permission model and run under that owner.

## Connection and TLS configuration

Use an Npgsql connection string with the actual host from the Supabase connection
settings, the dedicated login, and `SSL Mode=VerifyFull`. If needed, obtain the
database CA certificate through the provider and specify its local path as
`Root Certificate`. Keep the hostname that matches the certificate; do not turn
off validation to resolve a certificate error.

Example with placeholders (not usable credentials):

```text
Host=<database-host>;Port=5432;Database=<database>;Username=feedback_app;Passfile=<private-password-file>;SSL Mode=VerifyFull;Root Certificate=<trusted-ca-file>;Timeout=10;Command Timeout=30
```

Store passwords in a private PostgreSQL password file outside the repository,
with access restricted to your OS user, or use your local secret manager.
Npgsql supports `Passfile`; on Windows its default location is
`%APPDATA%\postgresql\pgpass.conf` with entries in
`hostname:port:database:username:password` format. Never paste credentials into
chat, commit them, or include them in test output. The future API checkpoint
will read a secret-backed `ConnectionStrings:Feedback` setting; it is not wired
up in this checkpoint.

`FeedbackDataSource.Create` rejects modes other than VerifyFull, disables GSS
encryption negotiation so TLS is used, and disables parameter/error-detail logging.
It does not connect, migrate, or seed on creation. The repository runs a single
parameterized SELECT against the fully qualified Feedback table and passes
cancellation through. Storage errors propagate for later HTTP-layer mapping;
there is no in-memory production fallback.

References: [Npgsql parameters](https://www.npgsql.org/doc/basic-usage.html),
[TLS and password files](https://www.npgsql.org/doc/security.html).

## Optional development seed

Run `seed.sql` separately and explicitly as the owner, only in a development
database after schema setup. It contains fictional IDs and can be repeated
without duplicating its rows. Existing rows with those primary keys are left
unchanged. It is never run by the API or test fixture.

Event `11111111-1111-4111-8111-111111111111` has ratings 5, 5, 3: count 3,
average 13/3, counts 0, 0, 1, 0, 2. A second event has rating 1 to demonstrate
isolation. An unknown event should have count 0 and a null average.

## Isolated integration tests

No PostgreSQL service, psql/Docker command, project UserSecretsId, or relevant
connection environment variables were found during this checkpoint. No live
database access is currently configured.

To enable the tests locally:

1. Provision a **dedicated disposable test database**, named exactly
   `feedback_test` or with a `feedback_test_` prefix, on a TLS-enabled PostgreSQL
   server. Never point tests at the normal Supabase database or shared development
   data. A separate PostgreSQL test server is suitable; a default Supabase
   database named `postgres` is deliberately refused by the test guard.
2. Run `schema.sql` there as the test owner, and provision a separate restricted
   reader login with only `feedback_reader` membership as above. The test owner
   must be able to repeat schema setup; both logins need CONNECT. Configure the
   trusted CA and private password file for both logins.
3. Set these environment variables **locally**, using your OS environment settings
   or secret manager, then launch the test process from that environment:
   - `FEEDBACK_TEST_ADMIN_CONNECTION`: Npgsql string for the dedicated test owner.
   - `FEEDBACK_TEST_READER_CONNECTION`: Npgsql string for the restricted test reader.
   Both must use VerifyFull and the same host, port, and explicit database name,
   with distinct usernames. Do not send their values in chat. An already-running
   Codex process may need restarting to inherit newly saved variables.
4. Run from the repository root:

   ```sh
   dotnet restore ClubEvents.slnx
   dotnet build ClubEvents.slnx --no-restore
   dotnet test ClubEvents.slnx --no-build --no-restore
   # To run only the live PostgreSQL checks:
   dotnet test ClubEvents.slnx --no-build --no-restore --filter Category=PostgreSQL
   ```

Tests verify both actual database names before writing, apply schema setup,
insert randomized event data, read through the restricted login, and clean up
only their own event rows. Database tests run serially within the test process;
use separate databases for concurrent test processes. No database/schema is
dropped or truncated. Roles and schema remain for repeat runs. A hard-killed
test process may leave its fictional rows in this disposable database.

Without either connection variable the four integration tests are explicitly
**skipped**, never reported as passing. With both variables set, invalid settings,
unreachable storage, certificate errors, schema problems, or failed assertions
fail the tests rather than silently skipping. Unit tests always run without a
database. The integration checks cover persisted summaries and event isolation,
mapping/null comments/UTC timestamps, table constraints, read-only permissions,
TLS in use, repeatable schema setup, the event index, and absence of foreign keys.
Seed execution and the eventual HTTP endpoint require separate verification.
