// Point d'entrée de l'API ASP.NET Core.
// Module 1 : squelette seulement. Les services (base de données, Identity, CORS…)
// seront branchés ici au fil des modules suivants.

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// Point de contrôle utilisé plus tard par Azure pour savoir si l'API est en vie.
app.MapGet("/health", () => Results.Ok(new { statut = "ok" }));

await app.RunAsync();

/// <summary>
/// Rendue publique pour que les tests d'intégration puissent démarrer l'API
/// en mémoire avec <c>WebApplicationFactory&lt;Program&gt;</c> (module 12).
/// </summary>
public partial class Program;
