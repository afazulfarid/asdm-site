using Asdm.Infrastructure.Persistance;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Http;

/// <summary>
/// L'API complète, démarrée EN MÉMOIRE (sans vrai port réseau) avec <see cref="WebApplicationFactory{TEntryPoint}"/> :
/// les tests lui envoient de vraies requêtes HTTP, qui traversent tous les middlewares, les endpoints,
/// les cas d'usage, le cache et une vraie base SQL Server.
/// </summary>
/// <remarks>
/// Environnement « Development » : les migrations sont appliquées au démarrage et OpenAPI est servi,
/// mais sans les données de démonstration (chaque test crée les siennes).
/// </remarks>
public sealed class ApiDeTest : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _chaineConnexion = ChaineDeTest.Nouvelle();

    /// <summary>Le site Blazor en local, autorisé par CORS dans appsettings.Development.json.</summary>
    public const string OrigineSite = "https://localhost:7139";

    public string ChaineConnexion => _chaineConnexion;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Asdm", _chaineConnexion);
        builder.UseSetting("Demonstration:Remplir", "false");
    }

    /// <summary>Démarre l'API (ce qui crée la base de test par les migrations).</summary>
    public Task InitializeAsync()
    {
        _ = Server;
        return Task.CompletedTask;
    }

    /// <summary>Écrit directement en base, comme le fera l'espace admin (module 7).</summary>
    public async Task EnregistrerAsync(params object[] entites)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        AsdmDbContext db = scope.ServiceProvider.GetRequiredService<AsdmDbContext>();
        db.AddRange(entites);
        await db.SaveChangesAsync();
    }

    /// <summary>Exécute du SQL brut : il ne passe PAS par EF Core, donc ne vide pas le cache.</summary>
    public async Task ExecuterSqlAsync(FormattableString sql)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AsdmDbContext>().Database.ExecuteSqlAsync(sql);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (AsyncServiceScope scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AsdmDbContext>().Database.EnsureDeletedAsync();
        }

        await DisposeAsync();
    }
}