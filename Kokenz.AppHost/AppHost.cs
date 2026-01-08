var builder = DistributedApplication.CreateBuilder(args);
var executionContext = builder.ExecutionContext;

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18");

var kokenzDatabase = postgres.AddDatabase("kokenz");

var kokenzMigrations = !executionContext.IsPublishMode
    ? builder.AddProject<Projects.Kokenz_Migrations>("kokenz-migrations")
        .WithReference(kokenzDatabase)
        .WaitFor(postgres)
    : null;

var kokenzWeb = builder.AddProject<Projects.Kokenz_Web>("kokenz-web")
    .WithReference(kokenzDatabase)
    .WaitFor(postgres);

if (kokenzMigrations is not null)
{
    kokenzWeb.WaitForCompletion(kokenzMigrations);
}

await builder.Build().RunAsync();
