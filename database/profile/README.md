# Profile Service — Setup

Contract: [`docs/milestone-4-contracts.md`](../../docs/milestone-4-contracts.md) §1.

## Run locally (no Supabase needed)

`appsettings.Development.json` sets `Profile:UseInMemory=true`, so the API uses an in-memory profile table and
image store. Data is lost when the API stops.

```bash
dotnet run --project src/Profile.Api --launch-profile http
```

- Health: <http://localhost:5107/health>
- Swagger: <http://localhost:5107/swagger>

Every profile route still needs a real Supabase access token whose `sub` matches the `{userId}` in the URL.
Sign in through a client, copy the access token, and paste it into Swagger's **Authorize** button.

## Run against the real Supabase project

1. **Schema and bucket (once per project).** In the Supabase SQL Editor, run [`schema.sql`](schema.sql).
   It creates `profile.profiles` and the private `profile-pictures` bucket (2 MB, JPEG/PNG only).
2. **JWT signing keys.** The project must use asymmetric signing keys (Settings → JWT Keys), since the API
   verifies tokens through the JWKS endpoint.
3. **Secrets.** From the repo root (the project already has a `UserSecretsId`):

   ```bash
   dotnet user-secrets set "Supabase:Url" "https://<ref>.supabase.co" --project src/Profile.Api
   ```

   ```bash
   dotnet user-secrets set "Supabase:ServiceRoleKey" "<service-role key>" --project src/Profile.Api
   ```

   ```bash
   dotnet user-secrets set "ConnectionStrings:ProfileDb" "Host=<host>;Port=5432;Database=postgres;Username=<user>;Password=<password>;SSL Mode=VerifyFull" --project src/Profile.Api
   ```

   ```bash
   dotnet user-secrets set "Profile:UseInMemory" "false" --project src/Profile.Api
   ```

   Never put these values in `appsettings*.json`, the client, or a commit. The service-role key bypasses
   row-level security for the whole project.
4. **Run** with the same `dotnet run` command. Deployed hosts use environment variables instead
   (`Supabase__ServiceRoleKey`, `ConnectionStrings__ProfileDb`, …).

To go back to in-memory mode:

```bash
dotnet user-secrets remove "Profile:UseInMemory" --project src/Profile.Api
```

## Manual check against the real bucket

The automated tests use in-memory doubles for the database and Storage. These steps check the real ones.

1. Configure the real project as above and start the API.
2. Sign in as user A through a client and copy the access token and user ID.
3. In Swagger, authorize with the token, then `PUT /profiles/{A}/picture` with a small PNG. Expect **200**.
4. In Supabase → Storage → `profile-pictures`, confirm an object under `{A}/`. Open
   `https://<ref>.supabase.co/storage/v1/object/public/profile-pictures/<object key>` in a private window.
   Expect an error (the bucket is private).
5. `GET /profiles/{A}/picture`. Expect **200** and the same image.
6. Upload a second picture. Expect the old object to be gone from the bucket.
7. Sign in as user B and call `GET /profiles/{A}/picture` with B's token. Expect **403**.
8. In Table Editor → `profile.profiles`, confirm one row for A pointing at the newest object.

Record the results in the PR.
