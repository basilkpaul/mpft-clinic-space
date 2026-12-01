# Running MPFT Clinic Space locally: step by step

SQL Server + **EF Core code-first migrations** edition, **no Docker required**. These instructions assume **Windows 10/11** (the usual NHS developer setup). Notes for Linux and macOS are in [step 12](#12-linux-and-macos-notes).

| You will run | Address |
|---|---|
| API (ASP.NET Core) | http://localhost:5080 |
| Web app (Vite dev server) | http://localhost:5173 ← open this one |
| Optional: smtp4dev inbox | http://localhost:5001 |
| Database | SQL Server LocalDB: `(localdb)\MSSQLLocalDB`, database `MpftClinicSpace` (created by EF Core migrations) |

Total time on a machine with nothing installed: about 20–30 minutes, most of it downloads.

---

## 1. Install the prerequisites

| Tool | Version | Get it | Check it |
|---|---|---|---|
| .NET SDK | 10.0.100 or later | https://dotnet.microsoft.com/download/dotnet/10.0 | `dotnet --list-sdks` |
| Node.js | 22 LTS or later (includes npm) | https://nodejs.org | `node -v` and `npm -v` |
| SQL Server | 2019 or later: **LocalDB**, Express or Developer | see step 2 | `sqllocaldb info` |
| Git | any | https://git-scm.com | `git --version` |
| dotnet-ef | 10.0.0, restored as a **local tool** from `backend/.config/dotnet-tools.json` | `dotnet tool restore` (step 5) | `dotnet ef --version` (run in `backend`) |
| *Optional:* SSMS or Azure Data Studio | latest | https://aka.ms/ssms | to look inside the database |

From PowerShell, `winget` installs most of them:

```powershell
winget install Microsoft.DotNet.SDK.10
winget install OpenJS.NodeJS.LTS
winget install Git.Git
winget install Microsoft.SQLServerManagementStudio   # optional
```

Close and reopen your terminal after installing so `dotnet`, `node` and `npm` are on the PATH.

### Which IDE?

All three work; pick one.

| IDE | Notes |
|---|---|
| **Visual Studio 2026** (Windows; Community edition is free) | Best .NET experience. **Visual Studio 2022 does not support .NET 10.** Install the *ASP.NET and web development* workload, which also installs LocalDB. Open `backend/ClinicSpace.sln`; run the frontend from a terminal |
| **VS Code** | Whole repo in one window. Extensions: **C# Dev Kit**, ESLint, Tailwind CSS IntelliSense, Vitest, **SQL Server (mssql)**, REST Client. Open the repo root folder; use two terminals (API + frontend) |
| **JetBrains Rider 2025.3+** | Cross-platform; .NET and React/TypeScript in one IDE |

---

## 2. Install SQL Server (choose one)

### Option A: SQL Server Express LocalDB (recommended for development)

LocalDB is a lightweight SQL Server that starts on demand. It needs no service configuration and uses your Windows login.

- If you have **Visual Studio 2022+** with the *ASP.NET and web development* or *Data storage and processing* workload, LocalDB is **already installed**.
- Otherwise, download the **SQL Server 2022 Express** installer (https://www.microsoft.com/sql-server/sql-server-downloads), choose **Download Media**, then **LocalDB**, and run `SqlLocalDB.msi`.

Check it works:

```powershell
sqllocaldb info                     # should list MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
sqllocaldb info MSSQLLocalDB        # State: Running
```

The default connection string already points at LocalDB, so there is **nothing to configure** for this option.

### Option B: SQL Server Express or Developer edition (full instance)

Install **SQL Server 2022 Express** (instance name `SQLEXPRESS`) or **Developer** (default instance) from the same download page, with *Database Engine Services* and **Windows Authentication**. Then set the connection string in step 4.

| Instance | Connection string |
|---|---|
| Express | `Server=.\SQLEXPRESS;Database=MpftClinicSpace;Trusted_Connection=True;TrustServerCertificate=True` |
| Developer / default | `Server=localhost;Database=MpftClinicSpace;Trusted_Connection=True;TrustServerCertificate=True` |
| SQL authentication | `Server=localhost;Database=MpftClinicSpace;User Id=clinicspace;Password=<password>;TrustServerCertificate=True` |

> `TrustServerCertificate=True` is for local development only, where SQL Server uses a self-signed certificate. Remove it in shared environments.

**You do not need to create the database or tables.** EF Core migrations create the `MpftClinicSpace` database and its tables, either automatically when the API starts in Development or with `dotnet ef database update` (step 6). The account you connect with needs permission to create a database (your Windows login does on LocalDB and on a local instance you installed).

---

## 3. Get the code

```powershell
git clone <your-repository-url> mpft-clinic-space
cd mpft-clinic-space
```

Or use the zip: **before extracting, right-click `mpft-clinic-space-efcore.zip` → Properties → tick Unblock → OK**. Otherwise Windows marks every extracted file as "from the internet", and `dotnet tool restore` and the `.ps1` scripts refuse to run (*"…came from another computer and might be blocked"*). If you've already extracted it:

```powershell
Get-ChildItem -Path C:\Projects\mpft-clinic-space -Recurse -File | Unblock-File
```

---

## 4. Configure the connection string (skip for LocalDB)

The default in `backend/src/ClinicSpace.Api/appsettings.json` is:

```
Server=(localdb)\MSSQLLocalDB;Database=MpftClinicSpace;Trusted_Connection=True;TrustServerCertificate=True
```

To use another server, **don't edit appsettings.json**. Store your value in .NET user secrets so it never gets committed:

```powershell
cd backend
dotnet user-secrets set "ConnectionStrings:ClinicSpace" "Server=.\SQLEXPRESS;Database=MpftClinicSpace;Trusted_Connection=True;TrustServerCertificate=True" --project src/ClinicSpace.Api
cd ..
```

(An environment variable also works: `$env:ConnectionStrings__ClinicSpace = "..."`.)

---

## 5. Restore tools and build the back end

```powershell
cd backend
dotnet tool restore        # installs dotnet-ef 10.0.0 from .config/dotnet-tools.json
dotnet restore
dotnet build
```

> `dotnet-tools.json` is a settings file read by `dotnet tool restore`. Don't run it as a command.

`dotnet restore` also checks every package against known vulnerabilities. Because warnings are errors, a vulnerable package **fails the restore** (`NU1902`/`NU1903`). Fix it by upgrading to the patched version given in the advisory link (see Troubleshooting).

---

## 6. Generate the initial migration, test, and create the database

### 6a. Generate the initial migration (one-time)

The repository ships **without** migration files. Generate them from the model with the EF Core tool, then commit them:

```powershell
dotnet ef migrations add InitialCreate --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations
# or, from the repo root: .\scripts\create-initial-migration.ps1
```

Expected: `Done.` and three files in `src/ClinicSpace.Infrastructure/Persistence/Migrations`: `<timestamp>_InitialCreate.cs`, `<timestamp>_InitialCreate.Designer.cs` and `ClinicSpaceDbContextModelSnapshot.cs`. Analyzers skip this folder, so the generated code won't trip the warnings-as-errors build.

### 6b. Run the tests

```powershell
dotnet test tests/ClinicSpace.UnitTests          # 58 tests, no database needed (includes the migrations-in-sync check)
sqllocaldb start MSSQLLocalDB
dotnet test tests/ClinicSpace.IntegrationTests   # migrates a temporary ClinicSpaceTests_* database on LocalDB, then drops it
```

`MigrationsTests` fails if an entity or configuration was changed without adding a migration. To run the integration tests against another server, set `CLINICSPACE_TEST_SQLSERVER` to a connection string **without** a database name:

```powershell
$env:CLINICSPACE_TEST_SQLSERVER = "Server=.\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True"
```

### 6c. Create the database

Use **either** option:

- **Let the API do it (default in Development).** `Database:ApplyMigrationsOnStartup` is `true` in `appsettings.Development.json`, so step 7 creates and migrates the database automatically.
- **Apply it explicitly** (what you would do against a shared database):

  ```powershell
  dotnet ef database update --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api
  # or: ..\scripts\update-database.ps1
  ```

  Expected output ends with `Applying migration '<timestamp>_InitialCreate'.` and `Done.`

`dotnet ef` reads the same connection string as the API: `appsettings.json`, then user secrets, then environment variables.

---

## 7. Run the API (terminal 1)

```powershell
cd backend
dotnet run --project src/ClinicSpace.Api
```

On first start you should see log lines like these:

```
info: Microsoft.EntityFrameworkCore.Migrations[20411]   Acquiring an exclusive lock for migration application...
info: Microsoft.EntityFrameworkCore.Migrations[20402]   Applying migration '<timestamp>_InitialCreate'.
info: ClinicSpace.Application.Seeding.DataSeeder                Seeded 44 buildings
info: ClinicSpace.Application.Seeding.DataSeeder                Seeded 14 users
info: ClinicSpace.Application.Seeding.DataSeeder                Seeded 4 sample requests
info: Microsoft.Hosting.Lifetime                                Now listening on: http://localhost:5080
```

(The exact EF log wording can vary between EF versions.) On later starts there are no pending migrations and the seed data already exists, so both steps are skipped. Check it is running: open http://localhost:5080/health and you should see `Healthy`.

Leave this terminal running.

---

## 8. Run the web app (terminal 2)

```powershell
cd frontend
npm install        # first time only
npm run dev
```

Open **http://localhost:5173**. Vite proxies `/api` calls to the API on port 5080, so the browser sees a single origin and the auth cookie works.

---

## 9. Try it

| Role | Email | Password |
|---|---|---|
| Requester | `riley.green@example.nhs.uk` (or any other requester in the seed data) | `Password123!` |
| Administrator | `pat.jones@example.nhs.uk` (also `aman.singh@…`, `sam.taylor@…`, `jordan.brown@…`) | `AdminPass!23` |

1. **As a requester:** sign in, then go to **New request**. Fill in the form, choosing Region, Site and Building in turn, tick the terms, and submit. The request appears in **My requests** as *Submitted*.
2. **Sign out**, then sign in **as an administrator.** **All requests** lists everything, with search, status filter and sorting. Open the request and **Accept** it (comment optional) or **Reject** it (reason required).
3. **Check the email:**
   - The API console (terminal 1) prints the email.
   - The `.eml` file is in `backend/src/ClinicSpace.Api/App_Data/emails/`. Double-click it to open it in Outlook.
4. **Sign back in as the requester.** My requests now shows *Accepted* or *Rejected*, and the request page shows the decision, the comment and the history.

To look at the data in SSMS, connect to `(localdb)\MSSQLLocalDB` with Windows Authentication, then open `MpftClinicSpace` → Tables. `dbo.__EFMigrationsHistory` lists the migrations that have been applied.

---

## 10. Changing the schema (adding a migration)

![Migrations workflow](architecture/06-migrations-workflow.png)

1. Change an entity in `ClinicSpace.Domain` and/or its mapping in `ClinicSpace.Infrastructure/Persistence/Configurations`.
2. Add a migration:
   ```powershell
   cd backend
   dotnet ef migrations add AddRoomNumber --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations
   # or: ..\scripts\add-migration.ps1 -Name AddRoomNumber
   ```
3. **Review** the generated `<timestamp>_AddRoomNumber.cs`. Check for data loss (dropped or renamed columns) and add data-migration SQL with `migrationBuilder.Sql(...)` if needed.
4. Run `dotnet test`. The unit test confirms the model and migrations agree, and the integration tests migrate a fresh database.
5. Apply it locally with `dotnet ef database update`, or just restart the API in Development.
6. Commit the code change and the migration together.

To undo the most recent migration **before it has been applied anywhere shared**: `dotnet ef migrations remove ...` (same `--project/--startup-project` arguments).

---

## 11. Optional extras

### 11a. Real SMTP email with smtp4dev (no Docker)

smtp4dev is a fake SMTP server with a web inbox, installed as a .NET tool:

```powershell
dotnet tool install --global Rnwood.Smtp4dev
smtp4dev --smtpport=2525 --urls=http://localhost:5001
```

In terminal 1, restart the API in SMTP mode:

```powershell
dotnet run --project src/ClinicSpace.Api --launch-profile "ClinicSpace.Api (SMTP via smtp4dev)"
# or: $env:Email__Mode = "Smtp"; dotnet run --project src/ClinicSpace.Api
```

Accept or reject a request, then open **http://localhost:5001** to read the email. The SMTP host and port are set under `Email:Smtp` in `appsettings.json` (defaults: `localhost:2525`, no TLS).

### 11b. Single-origin run (as it would be deployed)

```powershell
cd frontend
npm run build:api                          # builds the React app into backend/src/ClinicSpace.Api/wwwroot
cd ../backend
dotnet run --project src/ClinicSpace.Api   # open http://localhost:5080
```

### 11c. Deploying schema changes (DBA script or migration bundle)

For controlled environments, keep `Database:ApplyMigrationsOnStartup=false` and apply migrations from the release process:

```powershell
# Idempotent T-SQL: safe to run against any version of the database; good for DBA review
dotnet ef migrations script --idempotent --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api -o ..\database\ClinicSpace.migrations.sql
# or: ..\scripts\generate-sql-script.ps1

# Self-contained executable for a pipeline step (no SDK needed on the agent)
dotnet ef migrations bundle --self-contained -r win-x64 --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api -o ..\artifacts\efbundle.exe
..\artifacts\efbundle.exe --connection "Server=...;Database=MpftClinicSpace;..."
# or: ..\scripts\build-migration-bundle.ps1
```

### 11d. Publish to IIS (outline)

1. Install the **ASP.NET Core 10 Hosting Bundle** on the server and restart IIS (`iisreset`).
2. `cd frontend; npm ci; npm run build:api`
3. `cd ../backend; dotnet publish src/ClinicSpace.Api -c Release -o C:\inetpub\clinicspace`
4. In IIS Manager, create a site pointing at that folder. Set its application pool to **No Managed Code** and bind it to HTTPS.
5. Set `ASPNETCORE_ENVIRONMENT=Production` and the connection string as environment variables on the app pool or site (or in `appsettings.Production.json`). Give the app pool identity access to the database (`db_datareader`, `db_datawriter`).
6. Apply migrations through your normal DBA or release process (step 11c: idempotent script or bundle). Keep `Database:ApplyMigrationsOnStartup=false` and `Seed:Enabled=false` in production.

### 11e. Reset the database

```powershell
cd backend
dotnet ef database drop --force --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api
dotnet ef database update  --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api
# or: ..\scripts\reset-database.ps1
```

The next API start reseeds the demo data.

---

## 12. Linux and macOS notes

- **Linux:** SQL Server 2022 installs natively on Ubuntu and RHEL (https://learn.microsoft.com/sql/linux/quickstart-install-connect-ubuntu). Use SQL authentication, for example `Server=localhost;Database=MpftClinicSpace;User Id=sa;Password=<password>;TrustServerCertificate=True`, set with `dotnet user-secrets` as in step 4. For tests, set `CLINICSPACE_TEST_SQLSERVER` the same way without `Database=`.
- **macOS:** there is no native SQL Server for macOS. Without Docker, use a SQL Server on another machine or VM, or a free **Azure SQL Database**, and point the connection string at it.
- LocalDB is Windows-only, so on Linux and macOS you must set the connection string.
- Use `./scripts/ef.sh init | update | add <Name> | script | reset` instead of the PowerShell scripts.

---

## 13. Troubleshooting

| Symptom | Fix |
|---|---|
| `A network-related or instance-specific error… (provider: SQL Network Interfaces, error: 50)` with LocalDB | Run `sqllocaldb start MSSQLLocalDB`. If it still fails: `sqllocaldb delete MSSQLLocalDB`, then `sqllocaldb create MSSQLLocalDB -s` |
| `Cannot open database "MpftClinicSpace"… Login failed` | The database doesn't exist yet and migrations didn't run. Run `dotnet ef database update` (step 6), or make sure `ApplyMigrationsOnStartup` is true in Development. Your login needs `dbcreator` to create it |
| `dotnet ef` not found | Run `dotnet tool restore` in the `backend` folder, then use `dotnet ef` or `dotnet tool run dotnet-ef` |
| `…/dotnet-tools.json is not recognized as the name of a cmdlet` | It's a settings file, not a command: run `dotnet tool restore` instead |
| `Your startup project 'ClinicSpace.Api' doesn't reference Microsoft.EntityFrameworkCore.Design` | Always pass `--startup-project src/ClinicSpace.Api`. The API project references the Design package |
| `The model for context 'ClinicSpaceDbContext' has pending changes` (on start, or a failing `MigrationsTests`) | Add a migration for your change (step 10). If the database hasn't been deployed anywhere shared yet, you can instead regenerate the initial migration: `.\scripts\regenerate-initial-migration.ps1` |
| API stops with *"No EF Core migrations were found"*, or `MigrationsTests` says *"No migrations found"* | You haven't generated the initial migration yet: step 6a |
| `Navigation '…' was not found` from `ClinicSpaceDbContextModelSnapshot.cs` | The migration files were edited by hand or are out of date. Regenerate them: `.\scripts\regenerate-initial-migration.ps1`, then `dotnet build --no-incremental` |
| `CA1861` (or other analyzer errors) in `Persistence/Migrations/*.cs` | The `[**/Persistence/Migrations/*.cs] generated_code = true` section is missing from the repo-root `.editorconfig`. Add it back |
| `…dotnet-tools.json came from another computer and might be blocked` | Files extracted from a downloaded zip are blocked by Windows. Run `Get-ChildItem -Recurse -File \| Unblock-File` in the repo folder (step 3) |
| `.ps1 … is not digitally signed` | Same cause: unblock the files (step 3) |
| `error NU1902` / `NU1903: Package 'X' has a known … vulnerability` on restore | Upgrade the package to the patched version shown in the advisory link (`dotnet add src/<Project> package X --version <patched>`); for a transitive package, add a direct reference to the patched version. Then check with `dotnet list package --vulnerable --include-transitive`. Don't suppress the warning |
| `CS8604: Possible null reference argument … 'password'` in `SmtpEmailSender.cs` | Older copy of the code with a newer MailKit: pass `settings.Smtp.Password ?? string.Empty` |
| `There is already an object named 'Users' in the database` | The database was created another way (for example from the SQL-script edition) and has no `__EFMigrationsHistory`. Drop it (step 11e) and run the migrations again |
| `The certificate chain was issued by an authority that is not trusted` | Add `TrustServerCertificate=True` (development only) |
| Port 5080 or 5173 already in use | Change `applicationUrl` in `Properties/launchSettings.json`, or Vite's `server.port`. If the API port changes, set `API_URL=http://localhost:<port>` before `npm run dev` |
| Sign-in returns *Too many attempts* | The login rate limit is 10 per minute. Wait one minute |
| No `.eml` files | Emails are only sent on accept or reject. Check that `Email:Mode` is `File` and look at the API console output |
| `npm install` fails behind the Trust proxy | Configure npm's proxy (`npm config set proxy …` / `https-proxy …`) or use the internal registry |
