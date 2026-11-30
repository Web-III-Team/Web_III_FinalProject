# Run our Milestone 4 profile/security demo

This is our app's setup, not instructions for the external team's project. The Part 2 review branch was originally created from Milestone3; PR #96 now targets feature/milestone-4-security. Its review-only checkout may not contain the Part 1 Profile API. Run the demo in a separate checkout of feature/milestone-4-security; do not merge application code into the review branch just to run it.

## 1. Get the app

Install .NET 10 SDK and Node.js 20+ with npm. In PowerShell:

```powershell
git clone --branch feature/milestone-4-security https://github.com/Web-III-Team/Web_III_FinalProject.git Web_III_M4_Demo
cd Web_III_M4_Demo
git rev-parse HEAD
dotnet restore ClubEvents.slnx
dotnet build ClubEvents.slnx --no-restore
```

Record that SHA for your demo. If already cloned, use that checkout's repository root. Do not start duplicate servers on the same ports.

## 2. Configure sign-in

Copy src/ClubEvents.Client/.env.example to .env.local in that same folder. Fill in the public settings from the team's configured authentication project:

```text
VITE_REGISTRATION_API_URL=http://localhost:5104
VITE_ATTENDANCE_API_URL=http://localhost:5105
VITE_PROFILE_API_URL=http://localhost:5107
VITE_SUPABASE_URL=<your HTTPS project URL>
VITE_SUPABASE_PUBLISHABLE_KEY=<public sb_publishable_ key>
VITE_OAUTH_CLIENT_ID=<registered public OAuth client ID>
```

No service-role key, client secret, database password or bearer token belongs in a VITE setting or source control. The authentication administrator must configure the OAuth callback http://localhost:5175/oauth/callback and the authorization/consent page used by this client. Use an existing registered test account; this frontend has no sign-up screen. Ask the project administrator to provision one securely if needed. Invented credentials will not work.

## 3. Start Profile API

From the demo repository root in terminal 1:

```powershell
$env:Auth__Authority='https://<your-project>.supabase.co/auth/v1'
$env:Auth__Audience='authenticated'
$env:Profile__UseInMemory='true'
dotnet run --project src/Profile.Api --launch-profile http
```

The launch profile sets Development. Open http://localhost:5107/swagger. Local HTTP is for development only. Ensure the authority matches the frontend project. Development config permits http://localhost:5175; do not substitute 127.0.0.1 without adjusting the allowed origin.

This mode stores profile metadata and pictures in the API process. It shares pictures across independent browsers connected to that process, but loses them on restart. It does not prove durable database storage, hosted storage permissions or production HTTPS. Never substitute memory mode silently when a database fails. Persistent mode requires the reviewed database/schema and private storage setup, configured with local user-secrets or server environment variables; consult the Part 1 branch's docs/milestone-4-live-readiness.md before claiming persistence.

## 4. Start Dylan's frontend

In terminal 2, from the demo repository root:

```powershell
cd src/ClubEvents.Client
npm ci
npm run dev -- --host localhost --port 5175 --strictPort
```

Open http://localhost:5175, sign in and select Profile. Only Profile API is needed for the picture demonstration; Registration and Attendance tabs require their respective APIs.

For those tabs, start separate terminals at the root with the same Auth__Authority and Auth__Audience environment settings, then run:

```powershell
dotnet run --project src/Registration.Api --launch-profile http
# Separate terminal:
dotnet run --project src/Attendance.Api --launch-profile http
```

These use ports 5104 and 5105; configure their downstream services before demonstrating event-dependent actions. The four frontends are separate apps, not a single combined UI. Venue, Feedback and Clubs/Events setup remains documented in README.md and docs/clubs-events-setup.md on the app branch; their database prerequisites are not met merely by starting Profile.

## 5. Demonstrate security

1. In Swagger without authorization, GET /profiles/11111111-1111-4111-8111-111111111111 should return 401. That UUID has valid syntax; this does not establish a profile exists.
2. Sign in and upload a fictional JPEG/PNG under 2 MB. Show the saved image.
3. Open Edge independently, visit the same localhost:5175, sign into the same account, open Profile and refresh. Show the same picture; replace it and refresh the first browser.
4. Use a different test account to verify another user's profile cannot be read or replaced. Do not expose tokens in the recording.
5. Try an oversized or invalid image; show rejection and that the prior picture remains unchanged.
6. Sign out in one browser and confirm the other remains signed in. Record observed results, not just expected behavior.

Do not restart the API during the in-memory sharing demonstration. A restart-persistence check requires persistent storage and must be labelled unexecuted in memory mode.

## 6. Validation and shutdown

```powershell
dotnet test ClubEvents.slnx
# In src/ClubEvents.Client:
npm test
npm run build
```

Report passed, failed, skipped and unexecuted checks separately. Live database tests require isolated configured databases; skipped checks are not passes. These commands are provided for the operator, not a claim they were executed for this documentation checkpoint. Stop each server with Ctrl+C. Restart Vite after changing .env.local. Connection refused means the corresponding server is not running; a 401 is an authentication result, not a storage connectivity test.
