// Point d'entrée de l'API ASP.NET Core.
// En haut : on DÉCLARE les services (injection de dépendances).
// En bas : on décrit le TRAJET d'une requête HTTP (middlewares), puis les adresses (endpoints).

using System.Text.Json.Serialization;

using Asdm.Api.Authentification;
using Asdm.Api.Developpement;
using Asdm.Api.Endpoints;
using Asdm.Application;
using Asdm.Infrastructure;
using Asdm.Infrastructure.Identite;
using Asdm.Infrastructure.Persistance;
using Asdm.Infrastructure.Photos;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

if (ComptesBureau.EstUneCommande(args))
{
    // Pour une commande, la console ne doit montrer que son résultat, pas le journal des requêtes SQL.
    builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
}

// ---------- Services ----------

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Asdm")
    ?? throw new InvalidOperationException(
        "Chaîne de connexion « ConnectionStrings:Asdm » absente. En local, elle est dans appsettings.Development.json ; "
        + "sur Azure, elle viendra d'un secret (module 11)."));

// Le dossier des photos, relatif au dossier de l'API (et non au dossier depuis lequel on la lance).
builder.Services.PostConfigure<StockagePhotosOptions>(options =>
    options.Dossier = Path.GetFullPath(options.Dossier, builder.Environment.ContentRootPath));

// --- Authentification : « qui êtes-vous ? » ---
// Des jetons (« Bearer ») plutôt que des cookies : le site et l'API sont sur deux adresses différentes,
// et sans cookie, aucune autre page web ne peut agir à la place du bureau (attaque CSRF).
builder.Services
    .AddAuthentication(IdentityConstants.BearerScheme)
    .AddBearerToken(IdentityConstants.BearerScheme, options =>
    {
        options.BearerTokenExpiration = TimeSpan.FromMinutes(30);   // un jeton volé ne sert pas longtemps
        options.RefreshTokenExpiration = TimeSpan.FromHours(12);    // au-delà, il faut se reconnecter
    });

builder.Services
    .AddIdentityCore<Utilisateur>(options =>
    {
        // Mot de passe : la LONGUEUR protège mieux que les règles compliquées (recommandations ANSSI et NIST).
        options.Password.RequiredLength = 12;
        options.Password.RequiredUniqueChars = 6;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Verrouillage : 5 essais ratés (mot de passe ou code) bloquent le compte 15 minutes.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AsdmDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders() // codes de l'application d'authentification, réinitialisation du mot de passe
    .AddErrorDescriber<MessagesIdentite>();

// --- Autorisation : « avez-vous le droit ? » ---
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Politiques.Bureau, politique => politique
        .RequireAuthenticatedUser()
        .RequireRole(Roles.Bureau)
        .RequireClaim(Politiques.ClaimMethode, Politiques.DoubleAuthentification));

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
    document.Info.Description = "Contenus publics du site de l'ASDM et espace admin du bureau.";
    return Task.CompletedTask;
}));

// CORS : le navigateur n'autorise une page de www.asdm-monimoimdji.fr à lire les réponses
// de api.asdm-monimoimdji.fr que si l'API le permet explicitement. On ne l'autorise que pour NOTRE site.
string[] originesAutorisees = builder.Configuration.GetSection("Cors:Origines").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(politique => politique
    .WithOrigins(originesAutorisees)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("Authorization", "Content-Type")
    .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));

var app = builder.Build();

// ---------- Commandes de gestion des comptes (dotnet run -- creer-compte-bureau …) ----------

if (ComptesBureau.EstUneCommande(args))
{
    if (app.Environment.IsDevelopment())
    {
        await BaseLocale.MigrerAsync(app);
    }

    return await ComptesBureau.ExecuterAsync(app.Services, args);
}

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

// Les photos téléversées, servies sous /photos/. Leur nom ne change jamais (un Guid) :
// le navigateur peut les garder un an sans redemander.
string dossierPhotos = app.Services.GetRequiredService<IOptions<StockagePhotosOptions>>().Value.Dossier;
Directory.CreateDirectory(dossierPhotos);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(dossierPhotos),
    RequestPath = "/photos",
    OnPrepareResponse = contexte =>
    {
        contexte.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        contexte.Context.Response.Headers.XContentTypeOptions = "nosniff";
    },
});

app.UseCors();
app.UseAuthentication(); // lit le jeton et identifie l'utilisateur
app.UseAuthorization();  // vérifie ses droits sur l'endpoint demandé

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
app.MapAuthentification();
app.MapEspaceAdmin();

await app.RunAsync();
return 0;

/// <summary>
/// Rendue publique pour que les tests d'intégration puissent démarrer l'API
/// en mémoire avec <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;