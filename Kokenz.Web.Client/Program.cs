using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Kokenz.Shared.Services;
using Kokenz.Web.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IGoalService, GoalService>();

await builder.Build().RunAsync();
