// Point d'entrée de l'API ASP.NET Core.
// En haut : on DÉCLARE les services (injection de dépendances).
// En bas : on décrit le TRAJET d'une requête HTTP (middlewares), puis les adresses (endpoints).

using System.Text.Json.Serialization;

using Asdm.Api.Developpement;
using Asdm.Api.Endpoints;
using Asdm.Application;
using Asdm.Infrastructure;

using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Asdm")
    ?? throw new InvalidOperationException(
        "Chaîne de connexion « ConnectionStrings:Asdm » absente. En local, elle est dans appsettings.Development.json ; "
        + "sur Azure, elle viendra d'un secret (module 11)."));

// Sérialisation JSON : les enums partent en texte (« Education ») plutôt qu'en nombre (0),
// le site n'a pas à connaître l'ordre interne des valeurs.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Erreurs au format standard « Problem Details » (JSON), même pour une exception imprévue.
builder.Services.AddProblemDetails();

// Description OpenAPI : la liste des endpoints, de leurs paramètres et de leurs réponses, lisible par des outils.
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "API de l'ASDM";
    document.Info.Description = "Contenus publics du site de l'ASDM : projets, actualités et campagnes HelloAsso.";
    return Task.CompletedTask;
}));

// CORS : le navigateur n'autorise une page de www.asdm-monimoimdji.fr à lire les réponses
// de api.asdm-monimoimdji.fr que si l'API le permet explicitement. On ne l'autorise que pour NOTRE site.
string[] originesAutorisees = builder.Configuration.GetSection("Cors:Origines").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(politique => politique
    .WithOrigins(originesAutorisees)
    .WithMethods("GET"))); // lecture seule pour l'instant ; l'espace admin (module 7) ajoutera ses méthodes

var app = builder.Build();

// ---------- Trajet d'une requête ----------

// Une exception imprévue devient une réponse 500 propre, sans détail technique.
// Exception : un paramètre illisible (?page=abc) est une erreur du CLIENT, elle garde son code 400.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException mauvaiseRequete
        ? mauvaiseRequete.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();  // un 404 ou 400 « vide » reçoit aussi un corps Problem Details
app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar : page pour lire la documentation et essayer l'API
    await BaseLocale.PreparerAsync(app);
}

// ---------- Endpoints ----------

// Point de contrôle utilisé plus tard par Azure pour savoir si l'API est en vie.
app.MapGet("/health", () => Results.Ok(new { statut = "ok" })).ExcludeFromDescription();

app.MapContenusPublics();

await app.RunAsync();

/// <summary>
/// Rendue publique pour que les tests d'intégration puissent démarrer l'API
/// en mémoire avec <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;