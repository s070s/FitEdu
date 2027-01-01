# Project profile: FitEdu

## For every helper

- Blazor on ASP.NET Core 10, clean layers in `src/` (Domain, Application, Infrastructure, Shared, Web), EF Core 10 on SQL Server. Solution: `FitEdu.sln`, branch `master`.
- Build `dotnet build`; every compiler or analyzer warning fails the Release build of `tools/check.ps1`. Package versions: `Directory.Packages.props`, lock files included.
- Texts exist in English and Greek (`.resx`): change both.
- The app's default database is SQL Server LocalDB, which exists only on Windows; the tests need no SQL Server (EF InMemory and SQLite).
- No GitHub Actions: every check runs locally. `pwsh` may be missing in a cloud container: run the steps of `tools/check.ps1` one by one there.

## For tester

- xUnit, Shouldly, NSubstitute and bUnit under `tests/`, one project per layer: `dotnet test tests/FitEdu.<Layer>.Tests --filter "FullyQualifiedName~<name>"`.
- Browser tests: `tests/e2e` (Playwright, its own npm project) against a running app.
