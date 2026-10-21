# Implement (R-PIV) Skill

When executing an approved plan, follow the Research-Plan-Implement-Validate loop strictly in small slices. Do not combine slices into a single massive edit:
1. **Slice 1 (Repositories):** Write the data access layer and interfaces. Stop and ask for approval to run `dotnet build`.
2. **Slice 2 (Services):** Write the business logic. Reject invalid data here. Stop and ask for approval to run `dotnet build`.
3. **Slice 3 (Controllers):** Map HTTP endpoints to the service. Stop and ask for approval.
4. **Slice 4 (Validation):** Write xUnit tests for the new behavior. Ensure `dotnet test` passes.