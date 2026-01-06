var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18");

var kokenzDatabase = postgres.AddDatabase("kokenz");

builder.AddProject<Projects.Kokenz_Web>("kokenz-web")
    .WithReference(kokenzDatabase)
    .WaitFor(postgres);

await builder.Build().RunAsync();
