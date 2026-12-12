# Enterprise Asset Management System (EAMS)

Codveda Technologies - Level 2 Task 2

## Technology stack

- ASP.NET Core MVC and REST API
- .NET 10
- Entity Framework Core 10
- PostgreSQL
- Razor views
- Serilog
- Swagger / OpenAPI

## Modules

- Enterprise dashboard
- Asset inventory
- Categories and departments
- Employee management
- Asset allocation and return
- Maintenance management
- Financial reporting

## Financial reporting

The /reports/financial route reports purchase cost, current value,
value change and completed maintenance expenditure by currency.

Currencies are not combined or converted. Maintenance expenditure
uses the associated asset currency. Value change is not an accounting
depreciation calculation.

## Build

From the AssetManagement directory:

    dotnet restore
    dotnet build -c Debug
    dotnet build -c Release

## Verification

The GitHub Actions maintenance workflow provisions disposable
PostgreSQL, applies committed migrations, checks schema constraints,
seeds fixtures and executes the isolated MVC lifecycle suite.

Never generate a replacement initial migration merely to run tests.

The Python verification script requires an isolated --test-api
instance and seeded disposable database.

    python Verification/verify_maintenance_mvc.py

Do not run mutation verification against the development database.

## Status

Core functionality is implemented. Maintenance and financial
verification passed pre-merge CI. Consolidated local verification
and broader acceptance checks remain outstanding.

See ../../docs/eams-autonomous-handover.md for detailed evidence.


## Local Verification Results

Verified on 12 December 2026:

- Debug and Release builds passed.
- EF Core migration snapshot is consistent.
- Six PostgreSQL schema constraint assertions passed.
- Repository integration: 60/60.
- Business-service integration: 115/115.
- MVC maintenance lifecycle: passed.
- Financial reporting integration: passed.
- Isolated database and HTTP environment: passed.

Total repository and business assertions: 175 passed, 0 failed.

Local acceptance is complete. Consolidated GitHub Actions
verification remains the final remote acceptance gate.

See the repository handover documentation for detailed evidence.
