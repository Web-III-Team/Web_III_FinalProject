# M5-03 local AppHost validation

Validated on December 5, 2026 with .NET SDK 10.0.404, Aspire 17.0.0,
Node.js 22.18.0, and Docker Desktop using its Linux engine.

| Check | Observed result |
|---|---|
| Backend build | Zero warnings and errors. |
| Backend tests | 848 passed, 0 failed, 16 opt-in PostgreSQL tests skipped. |
| React client | Production build succeeded. All 35 frontend tests passed. Aspire startup left the npm lockfile unchanged. |
| Initial Aspire startup | Seven APIs returned HTTP 200 with the expected health response, and the React client returned HTTP 200 at `http://localhost:5175`. |
| Browser API configuration | Registration, Attendance, and Profile allowed the exact local frontend origin. |
| Local database setup | The setup process completed before API startup, and each of the seven databases contained its service's schema and business tables. |
| Local persistence | The setup process ran successfully again after an AppHost restart. A synthetic Venues row survived the restart and was removed after verification. |
| Standalone API | Running Clubs with its HTTP launch profile returned `{"service":"Clubs","status":"ok"}` at `http://localhost:5101/health`. |

[Screenshot of the running resources](../m5-aspire-dashboard.png)

The signed-in browser journey requires the team's identity provider settings
and test account. Live Profile uploads also require the server-side storage
key and private bucket. Azure deployment evidence is tracked under
[M5-04 (#106)](https://github.com/Web-III-Team/Web_III_FinalProject/issues/106).
