var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Kokenz_Web>("kokenz-web");

await builder.Build().RunAsync();
