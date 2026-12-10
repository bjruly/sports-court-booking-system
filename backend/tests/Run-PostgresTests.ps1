[CmdletBinding()]
param(
    [switch]$All
)

$ErrorActionPreference = 'Stop'
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$runnerDirectory = Join-Path $repoRoot 'artifacts\postgres-integration-runner'
$runnerProject = Join-Path $runnerDirectory 'PostgresRunner.csproj'
$infrastructureProject = Join-Path $repoRoot 'backend\src\SportsCourtBooking.Infrastructure\SportsCourtBooking.Infrastructure.csproj'

if (-not (Test-Path -LiteralPath (Join-Path $repoRoot '.env'))) {
    throw 'Create .env from .env.example and start PostgreSQL before running these tests.'
}

New-Item -ItemType Directory -Path $runnerDirectory -Force | Out-Null
$escapedReference = [System.Security.SecurityElement]::Escape($infrastructureProject)
$projectContent = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$escapedReference" />
  </ItemGroup>
</Project>
"@

$programContent = @'
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SportsCourtBooking.Infrastructure.Data;

var settings = File.ReadAllLines(".env")
    .Where(line => !string.IsNullOrWhiteSpace(line) && !line.TrimStart().StartsWith('#') && line.Contains('='))
    .Select(line => line.Split('=', 2))
    .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim().Trim('"', '\''));
var adminBuilder = new NpgsqlConnectionStringBuilder
{
    Host = "localhost", Port = 5432, Database = "postgres",
    Username = settings["POSTGRES_USER"], Password = settings["POSTGRES_PASSWORD"]
};
var databaseName = "scbs_test_" + Guid.NewGuid().ToString("N");
if (!Regex.IsMatch(databaseName, "^scbs_test_[a-f0-9]{32}$") ||
    string.Equals(databaseName, settings["POSTGRES_DB"], StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Invalid isolated database name.");

var all = args.Contains("--all");
var resultsDirectory = Path.GetFullPath("artifacts/postgres-integration-results");
Directory.CreateDirectory(resultsDirectory);
var testBuilder = new NpgsqlConnectionStringBuilder(adminBuilder.ConnectionString) { Database = databaseName };
await using var admin = new NpgsqlConnection(adminBuilder.ConnectionString);
await admin.OpenAsync();
await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
    await create.ExecuteNonQueryAsync();
Console.WriteLine($"Created isolated test database: {databaseName}");
var cleaned = false;
var exitCode = 1;
try
{
    await using (var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(testBuilder.ConnectionString).Options))
    {
        await context.Database.MigrateAsync();
        await context.EnsureBookingSchemaAsync();
        context.SyncIdentitySequences();
    }

    var start = new ProcessStartInfo("dotnet")
    {
        UseShellExecute = false, CreateNoWindow = true,
        RedirectStandardOutput = true, RedirectStandardError = true
    };
    foreach (var arg in new[] { "test", "SportsCourtBooking.sln", "--no-restore" })
        start.ArgumentList.Add(arg);
    if (!all)
    {
        start.ArgumentList.Add("--filter");
        start.ArgumentList.Add("FullyQualifiedName~PostgreSqlIntegrationTests");
    }
    start.ArgumentList.Add("--logger");
    start.ArgumentList.Add("trx;LogFileName=" + (all ? "all-with-postgres.trx" : "postgres-only.trx"));
    start.ArgumentList.Add("--results-directory");
    start.ArgumentList.Add(resultsDirectory);
    start.Environment["RUN_POSTGRES_INTEGRATION_TESTS"] = "1";
    start.Environment["SPORTS_COURT_TEST_CONNECTION"] = testBuilder.ConnectionString;
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start dotnet test.");
    var outputTask = process.StandardOutput.ReadToEndAsync();
    var errorTask = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    Console.Write(await outputTask);
    Console.Error.Write(await errorTask);
    exitCode = process.ExitCode;
    if (exitCode == 0)
    {
        var results = XDocument.Load(Path.Combine(resultsDirectory, all ? "all-with-postgres.trx" : "postgres-only.trx"));
        XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
        var counters = results.Descendants(ns + "Counters").Single();
        var pgResults = results.Descendants(ns + "UnitTestResult")
            .Where(test => ((string?)test.Attribute("testName"))?.Contains(".PostgreSqlIntegrationTests.") == true)
            .ToList();
        if (pgResults.Count == 0 || pgResults.Any(test => (string?)test.Attribute("outcome") != "Passed") ||
            (int)counters.Attribute("notExecuted")! != 0 || (int)counters.Attribute("failed")! != 0)
        {
            exitCode = 1;
            throw new InvalidOperationException("The PostgreSQL tests did not all execute and pass. Inspect the TRX report.");
        }
        Console.WriteLine($"Verified TRX: {counters.Attribute("passed")!.Value} passed, " +
            $"{counters.Attribute("failed")!.Value} failed, {counters.Attribute("notExecuted")!.Value} skipped.");
    }
}
finally
{
    NpgsqlConnection.ClearAllPools();
    // This identifier is generated above; never accept a database name supplied by the user.
    if (!Regex.IsMatch(databaseName, "^scbs_test_[a-f0-9]{32}$"))
        throw new InvalidOperationException("Refusing to remove an unexpected database.");
    await using var drop = new NpgsqlCommand($"DROP DATABASE \"{databaseName}\" WITH (FORCE)", admin);
    await drop.ExecuteNonQueryAsync();
    cleaned = true;
    Console.WriteLine("Removed isolated test database. Demo database and Docker services were left running.");
    File.WriteAllText(Path.Combine(resultsDirectory, all ? "all-run.json" : "postgres-run.json"),
        JsonSerializer.Serialize(new
        {
            mode = all ? "all" : "postgres-only", database = databaseName,
            completedAtUtc = DateTime.UtcNow, testExitCode = exitCode, databaseRemoved = cleaned
        }, new JsonSerializerOptions { WriteIndented = true }));
}
return exitCode;
'@

[System.IO.File]::WriteAllText($runnerProject, $projectContent, (New-Object System.Text.UTF8Encoding($false)))
[System.IO.File]::WriteAllText((Join-Path $runnerDirectory 'Program.cs'), $programContent, (New-Object System.Text.UTF8Encoding($false)))

Push-Location -LiteralPath $repoRoot
try {
    dotnet restore (Join-Path $repoRoot 'SportsCourtBooking.sln') --ignore-failed-sources
    if ($LASTEXITCODE -ne 0) { throw "Solution restore failed with exit code $LASTEXITCODE." }
    dotnet restore $runnerProject --ignore-failed-sources
    if ($LASTEXITCODE -ne 0) { throw "Runner restore failed with exit code $LASTEXITCODE." }
    if ($All) {
        dotnet run --project $runnerProject --no-restore -- --all
    } else {
        dotnet run --project $runnerProject --no-restore
    }
    if ($LASTEXITCODE -ne 0) { throw "PostgreSQL test run failed with exit code $LASTEXITCODE." }
} finally {
    Pop-Location
}
