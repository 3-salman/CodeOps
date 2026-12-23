# Development-only demo seed runner. Never run against Production.
$ErrorActionPreference = "Stop"

if ($env:ASPNETCORE_ENVIRONMENT -and $env:ASPNETCORE_ENVIRONMENT -ne "Development") {
    throw "Refusing to seed demo data outside the Development environment."
}

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Database__SeedDemoData = "true"

Write-Host "Applying EF Core migrations to library_management_dev..."
dotnet ef database update --project src/LibraryManagement.Infrastructure --startup-project src/LibraryManagement.Api

Write-Host "Seeding Development demo data..."
dotnet run --project src/LibraryManagement.Api -- --seed-only
Write-Host "Demo seed complete."
