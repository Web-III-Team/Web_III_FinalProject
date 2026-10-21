# John Abbott College Club Events - AI Developer Guidelines

## Tech Stack
- .NET 10 Minimal APIs
- C# 12+
- xUnit for testing
- Supabase PostgreSQL

## Architectural Rules
- **Service Boundaries:** Six independently runnable APIs. Do not share databases or schemas between services.
- **Data Access:** No cross-service database queries or foreign keys. Use REST over HTTP to verify cross-service data.
- **Pattern:** Flow is API Endpoint/DTO -> Business Service -> Repository Interface. Repositories handle storage; Services handle business rules.

## AI Skills
When asked to perform a workflow, read the corresponding skill file in `.github/skills/` before proceeding:
- Planning: Read `.github/skills/plan.md`
- Research: Read `.github/skills/research.md`
- Implementation: Read `.github/skills/implement.md`
- Validation: Read `.github/skills/validate.md`
- Review: Read `.github/skills/review.md`
