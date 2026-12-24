# Release and database handoff

## Current repository facts

- `Backend` targets .NET 10. Its migrations and `docker/docker-compose.yml` target PostgreSQL.
- `Backend/Infrastructure/DependencyInjection.cs` now uses the configured PostgreSQL connection string at runtime instead of EF InMemory.
- `Backend/Features/Auth` exposes profile read/update and password change. `PUT api/Auth/profile` changes only the signed-in user's full name, email and phone.
- `Desktop` is the WinForms application. The sample configuration is `Desktop/appsettings.example.json`; copy it to `appsettings.json` beside the published executable and set `Api:BaseUrl`.
- `Desktop/Services/PaymentService.cs` remains an independent SQL Server ADO.NET payment store. Its connection string comes from `SMART_SUPERMARKET_SQL_CONNECTION` or `PaymentDatabase:ConnectionString` in the copied appsettings file.
- `docs/09_Payment/schema.sql` creates only the legacy payment table. It is not the complete application schema and does not match the EF Core payment model. Do not use it to restore the whole application.
- There are 31 `DbSet` declarations. Migrations and `Backend/Database/Schema.PostgreSQL.sql` are PostgreSQL artifacts, not SQL Server T-SQL. The generated SQL includes shift and product-unit tables; `DbInitializer` seeds sample data when the API starts.

## Restore and run locally

1. Install the .NET 10 SDK and PostgreSQL, or use Docker Compose from `docker/`.
2. Set `Backend/appsettings.json` `ConnectionStrings:DefaultConnection` to the PostgreSQL instance.
3. From the repository root run `dotnet ef database update --project Backend/SmartSupermarket.Backend.csproj --startup-project Backend/SmartSupermarket.Backend.csproj`, or apply `Backend/Database/Schema.PostgreSQL.sql` with a PostgreSQL client.
4. Run the API with `dotnet run --project Backend/SmartSupermarket.Backend.csproj`; Swagger is at `/swagger`.
5. Copy `Desktop/appsettings.example.json` to `Desktop/appsettings.json` (or beside the published executable) and set the API URL. Set the SQL payment connection only if using the legacy ADO.NET payment module.

`AppDbContext` declares 31 DbSets, while the previous snapshot mapped 29 tables. The latest migration adds `ShiftSessions` and `ProductUnitConversions`, which runtime services use. Review the full idempotent script against the target before production use. Do not run the legacy payment SQL as a substitute.

## Publish WinForms

From the repository root:

```powershell
dotnet publish Desktop/Desktop.csproj -c Release -p:PublishProfile=WinX64-SelfContained
```

Copy the generated publish folder as a whole. Place the environment-specific `appsettings.json` beside the executable; keep credentials out of source control. This profile is a build recipe, not evidence of a successful second-machine deployment.

For machines that already have the .NET 10 Desktop Runtime, framework-dependent publish can be built with:

```powershell
dotnet publish Desktop/Desktop.csproj -c Release --no-restore -p:SelfContained=false -p:PublishSingleFile=false -p:UseSharedCompilation=false
```

The framework-dependent publish completed in this workspace. Self-contained publish could not restore Win-x64 runtime packs because NuGet TLS access failed.

## Checks run in this workspace

- `dotnet test Tests/Tests.csproj --no-restore -m:1 /nodeReuse:false /p:UseSharedCompilation=false`: 309 passed, 0 failed, including a regression check for two separate Staff shift histories.
- Framework-dependent WinForms publish produced `Desktop/bin/Release/net10.0-windows/publish/Desktop.exe` and copied `appsettings.example.json`.
- The Pkcs dependency is pinned to 9.0.21, which fixes the reported 9.0.4 advisories. NuGet restore could not reach nuget.org because the machine's TLS credential provider failed, so refreshed vulnerability data and package resolution still need confirmation after network access is restored.
- The generated PostgreSQL SQL script was not applied: the local PostgreSQL service refused connections at localhost:5432. No live SQL Server acceptance was completed either.
- Self-contained publish was blocked by unavailable Win-x64 runtime packs. A real second-machine launch and disconnection log capture remain outstanding.

## Required acceptance evidence

- Capture Admin and Staff login, invalid credentials, profile save and password-change success/failure.
- Log in with two distinct Staff accounts and capture each account's own shift history. The UI calls `GET /api/v1/shifts/sessions/my-history`; the server derives employee ID from the JWT.
- Capture the same WinForms screens at 100% and 150% Windows scaling.
- Capture Orders export progress and a completed workbook; capture Reports date filtering, preview/print and Excel/PDF close-shift report.
- Record order total, stock movement, import approval, payment status and role checks before and after each workflow using a real database.
- Test the published folder on a clean Windows machine with PostgreSQL/API reachable, then test API/database disconnection and retain logs.

These steps require a running backend/database and a second Windows environment. No screenshots or live SQL Server validation are claimed by this repository change.
