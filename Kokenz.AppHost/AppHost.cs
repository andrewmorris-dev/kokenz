var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Kokenz_Web>("kokenz-web");

builder.Build().Run();
