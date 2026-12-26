using Asdm.Client;
using Asdm.Client.Api;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Adresse de l'API, lue dans wwwroot/appsettings.json (en ligne) ou appsettings.Development.json (en local).
// Ces fichiers sont téléchargés par le navigateur : ils ne contiennent JAMAIS de secret.
string urlApi = builder.Configuration["Api:Url"]
    ?? throw new InvalidOperationException("Adresse de l'API absente : renseignez « Api:Url » dans wwwroot/appsettings.json.");

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(urlApi) });
builder.Services.AddScoped<ApiAsdm>();

await builder.Build().RunAsync();