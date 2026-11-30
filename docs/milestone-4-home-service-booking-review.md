# Milestone 4 Part 2 — Felipe’s Home Service Booking Platform review

- Reviewing team — Web-III-Team (ClubEvents).
- Reviewed team — Home Service Booking Platform. [Azure Repos repository](https://dev.azure.com/2468641/Home%20Service%20Booking%20Platform/_git/HomeServiceBookingPlatform)
- Assigned review branch — `feature/milestone-4-security` at `f373c141265e0fe0d0fcf18c657bb2f9d8178585`.
- Supplemental integration snapshot — `milestone-4` at `1ec5c23bf9f9342833749baca55e1fe6ccb90f07`, where the private profile and picture work landed.
- Human confirmation — Felipe Mesa Paredes personally checked both test files and confirmed the coverage gap before filing.

## Validation

The review used a read-only checkout and a temporary copy for execution. On the assigned branch, `dotnet build HomeServiceBookingPlatform.slnx --verbosity quiet` succeeded with zero warnings and errors using the installed .NET 11 SDK. The projects target .NET 10. `dotnet test HomeServiceBookingPlatform.slnx --no-build -m:1 --verbosity quiet` passed 764 tests with zero failures and skips.

The original backend started with `dotnet run --no-build --project HomeServiceBookingPlatform --launch-profile http`. It applied its migration, seeded an isolated LocalDB database, and listened on port 5101 before shutdown. Live Keycloak sign-in, browser logout, and startup of the complete nine-project workspace remain unverified. The test total applies to the assigned branch. The supplemental integration tests were inspected from source.

## Confirmed finding

**P2 · Tests · Add a profile-access regression test for MVC logout.** The cross-device API test starts a fresh anonymous client to model a signed-out session and separately checks token expiration. The MVC tests exercise antiforgery rejection and the controller’s sign-out result. The reviewed integration tests do not cover a successful MVC logout followed by a protected profile request from that same browser. A session-clearing regression could pass the existing checks. The work item calls for testing that session A must sign in again while independent session B can still retrieve the saved picture.

Evidence — `tests/ApiSecurity.IntegrationTests/UserProfileCrossDeviceTests.cs:81` and `tests/HomeServiceBookingPlatform.Api.Tests/BookingClientTests.cs:507` and `:518`, at the supplemental integration commit. Azure Boards searches for logout, sign out, and cross-device found no open duplicate. The filed issue is unassigned and links the completed related items #43 and #46. [Azure Boards Issue #62](https://dev.azure.com/2468641/Home%20Service%20Booking%20Platform/_workitems/edit/62)

## Rejected candidate

**Profile pictures are missing.** The assigned branch predates the picture merge. The integration snapshot contains picture storage, upload validation, and independent-client cross-device tests. The branch difference therefore did not support a team-wide missing-feature finding.

## Change to our testing guidance

Our own API cross-device tests model local client sign-out, and our existing cross-device verification notes separately record a manual browser check. The [Testing Skill](../.github/skills/testing.md) now requires the same client session before and after successful logout when a test claims browser sign-out coverage. This makes the distinction reusable in future reviews. [Our cross-device verification notes](https://github.com/Web-III-Team/Web_III_FinalProject/blob/9750ecbd01b448759af78c6f7d2da6cce9653cbf/docs/milestone-4-cross-device-verification.md#L27)
