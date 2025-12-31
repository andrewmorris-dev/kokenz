using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Kokenz.Shared.Services;
using Kokenz.Web.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

await builder.Build().RunAsync();