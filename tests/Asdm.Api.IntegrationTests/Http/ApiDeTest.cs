using Asdm.Infrastructure.Identite;
using Asdm.Infrastructure.Persistance;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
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

    /// <summary>Les photos téléversées pendant les tests vont dans un dossier temporaire, supprimé à la fin.</summary>
    public string DossierPhotos { get; } = Path.Combine(Path.GetTempPath(), $"asdm-photos-{Guid.NewGuid():N}");

    /// <summary>Adresse publique des photos en test (le Domaine exige https) ; l'API les sert sous /photos/.</summary>
    public const string UrlPhotos = "https://localhost/photos/";

    public string ChaineConnexion => _chaineConnexion;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Asdm", _chaineConnexion);
        builder.UseSetting("Demonstration:Remplir", "false");
        builder.UseSetting("Photos:Dossier", DossierPhotos);
        builder.UseSetting("Photos:UrlPublique", UrlPhotos);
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

    /// <summary>
    /// Crée un compte (avec le rôle « Bureau » si demandé) et renvoie son mot de passe, généré pour le test.
    /// </summary>
    public async Task<string> CreerCompteAsync(string email, bool bureau = true)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        UserManager<Utilisateur> comptes = scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();
        RoleManager<IdentityRole<Guid>> roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        string motDePasse = $"test-{Guid.NewGuid():N}";
        Utilisateur utilisateur = new() { UserName = email, Email = email };
        Assert.True((await comptes.CreateAsync(utilisateur, motDePasse)).Succeeded);

        if (bureau)
        {
            if (!await roles.RoleExistsAsync("Bureau"))
            {
                await roles.CreateAsync(new IdentityRole<Guid>("Bureau"));
            }

            await comptes.AddToRoleAsync(utilisateur, "Bureau");
        }

        return motDePasse;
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

        if (Directory.Exists(DossierPhotos))
        {
            Directory.Delete(DossierPhotos, recursive: true);
        }
    }
}