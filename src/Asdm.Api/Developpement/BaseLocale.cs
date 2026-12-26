using Asdm.Infrastructure.Persistance;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Api.Developpement;

/// <summary>Prépare la base locale au démarrage de l'API, en développement uniquement.</summary>
internal static class BaseLocale
{
    /// <summary>
    /// Applique les migrations manquantes (plus besoin de taper « dotnet ef database update »),
    /// puis ajoute les données de démonstration si <c>Demonstration:Remplir</c> vaut true.
    /// </summary>
    /// <remarks>En production, les migrations seront appliquées par le déploiement (module 11), jamais au démarrage.</remarks>
    public static async Task PreparerAsync(WebApplication app)
    {
        await MigrerAsync(app);

        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        AsdmDbContext db = scope.ServiceProvider.GetRequiredService<AsdmDbContext>();

        if (app.Configuration.GetValue<bool>("Demonstration:Remplir"))
        {
            // La photo d'exemple est servie par le site Blazor : sa première adresse HTTPS autorisée.
            string[] origines = app.Configuration.GetSection("Cors:Origines").Get<string[]>() ?? [];
            Uri urlSite = new(origines.FirstOrDefault(o => o.StartsWith("https://", StringComparison.Ordinal))
                ?? "https://localhost:7139");

            TimeProvider horloge = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await DonneesDemonstration.RemplirAsync(db, horloge.GetUtcNow(), urlSite, CancellationToken.None);
        }
    }

    /// <summary>Applique les migrations manquantes à la base locale.</summary>
    public static async Task MigrerAsync(WebApplication app)
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AsdmDbContext>().Database.MigrateAsync();
    }
}