using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Asdm.Application.Abstractions;
using Asdm.Infrastructure.Identite;
using Asdm.Infrastructure.Persistance;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

        // Les tests envoient beaucoup de messages depuis la même « adresse IP » : on relâche la limitation.
        // Le test de la limitation la resserre pour lui seul (voir ContactTests).
        builder.UseSetting("Contact:EnvoisParFenetre", "1000");

        // Les services de test sont ajoutés APRÈS ceux de Program.cs : ils remplacent les vrais.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton(Emails);
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    /// <summary>Les e-mails que l'API a « envoyés » pendant les tests.</summary>
    public EmailsEnvoyes Emails { get; } = new();

    /// <summary>
    /// Crée un membre du bureau, configure sa double authentification et renvoie un jeton d'accès complet.
    /// </summary>
    public async Task<string> JetonBureauAsync(HttpClient http)
    {
        string email = $"membre-{Guid.NewGuid():N}@exemple.fr";
        string motDePasse = await CreerCompteAsync(email);

        string jetonSimple = await JetonAsync(await http.PostAsJsonAsync("/api/auth/connexion", new { email, motDePasse }));

        using HttpRequestMessage lecture = new(HttpMethod.Get, "/api/auth/double-authentification");
        lecture.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonSimple);
        using HttpResponseMessage config = await http.SendAsync(lecture);
        string cle = JsonDocument.Parse(await config.Content.ReadAsStringAsync()).RootElement.GetProperty("cle").GetString()!;

        // Le code de la tranche précédente pour l'activation, celui de maintenant pour la connexion.
        using HttpRequestMessage activation = new(HttpMethod.Post, "/api/auth/double-authentification")
        {
            Content = JsonContent.Create(new { code = CodeApplication.Calculer(cle, DateTimeOffset.UtcNow.AddSeconds(-30)) }),
        };
        activation.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonSimple);
        using HttpResponseMessage activee = await http.SendAsync(activation);
        Assert.Equal(HttpStatusCode.OK, activee.StatusCode);

        return await JetonAsync(await http.PostAsJsonAsync(
            "/api/auth/connexion", new { email, motDePasse, code = CodeApplication.Calculer(cle, DateTimeOffset.UtcNow) }));
    }

    private static async Task<string> JetonAsync(HttpResponseMessage reponse)
    {
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        return JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement.GetProperty("accessToken").GetString()!;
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