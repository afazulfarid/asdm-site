using Asdm.Client;
using Asdm.Client.Admin;
using Asdm.Client.Api;

using Microsoft.AspNetCore.Components.Authorization;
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

// Espace admin du bureau : jetons de connexion, appels authentifiés, et « qui est connecté ? » pour les pages.
builder.Services.AddScoped<SessionBureau>();
builder.Services.AddScoped<ApiAdmin>();
builder.Services.AddScoped<EtatConnexion>();
builder.Services.AddScoped<CompteurMessages>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<EtatConnexion>());
builder.Services.AddCascadingAuthenticationState();

// Même règle que l'API (rôle Bureau + double authentification), pour l'affichage seulement :
// la vraie vérification est faite par l'API à chaque requête.
builder.Services.AddAuthorizationCore(options => options.AddPolicy(EtatConnexion.PolitiqueBureau, politique => politique
    .RequireRole("Bureau")
    .RequireClaim(EtatConnexion.ClaimSession, EtatConnexion.SessionVerifiee)));

await builder.Build().RunAsync();