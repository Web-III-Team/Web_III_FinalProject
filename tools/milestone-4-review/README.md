# Read-only review probes

These independently authored probes call the reviewed team's existing test host; they are not a patch or a copied implementation. They never call a live API, Keycloak or SQL Server. Test data exists only in EF InMemory. Signed disposable test tokens use their existing test signing key and real JWT handler. No token is printed.

Run against an isolated checkout at SHA `8e1649a4d21795f3473fe97d766ee898f6334e46` using .NET 10:

```powershell
$reviewedRoot = 'C:/path/to/isolated/McGillPortal_Project'
$env:ASPNETCORE_TEST_CONTENTROOT_MCGILLPORTAL_API = "$reviewedRoot/McGillPortal_ProjWeb3"
dotnet run --project tools/milestone-4-review/Probe.csproj "-p:ReviewedRoot=$reviewedRoot"
```

`REVIEW_PROBES` reports observed status codes and `defectObserved`. Exit 0 means the diagnostic ran, not that security passed. The expected secure behavior is documented alongside every observation. At the reviewed SHA all three probes reproduce defects. Build outputs are generated in the isolated checkout, with no tracked changes. Never run mutation testing or change the external project to repair these findings.
