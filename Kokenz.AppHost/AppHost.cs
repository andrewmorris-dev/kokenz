using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);
var executionContext = builder.ExecutionContext;

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18");

var kokenzDatabase = postgres.AddDatabase("kokenz");

var storage = builder.AddAzureStorage("storage");

if (!executionContext.IsPublishMode && builder.Configuration.GetValue("Storage:UseEmulator", true))
{
    storage.RunAsEmulator(emulator => emulator.WithDataVolume());
}

var mediaContainer = storage.AddBlobContainer("media");

var kokenzMigrations = !executionContext.IsPublishMode
    ? builder.AddProject<Projects.Kokenz_Migrations>("kokenz-migrations")
        .WithReference(kokenzDatabase)
        .WaitFor(postgres)
    : null;

var kokenzWeb = builder.AddProject<Projects.Kokenz_Web>("kokenz-web")
    .WithReference(kokenzDatabase)
    .WithReference(mediaContainer)
    .WaitFor(postgres);

if (kokenzMigrations is not null)
{
    kokenzWeb.WaitForCompletion(kokenzMigrations);
}

await builder.Build().RunAsync();
