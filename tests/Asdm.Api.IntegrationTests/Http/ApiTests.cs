using System.Net;
using System.Text.Json;

using Asdm.Domain.Actualites;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Projets;
using Asdm.Infrastructure.Persistance;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Http;

/// <summary>De vraies requêtes HTTP vers l'API démarrée en mémoire.</summary>
public class ApiTests(ApiDeTest api) : IClassFixture<ApiDeTest>
{
    private static readonly DateTimeOffset Maintenant = new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);

    private readonly HttpClient _http = api.CreateClient();

    private async Task<JsonElement> LireJson(string adresse)
    {
        HttpResponseMessage reponse = await _http.GetAsync(new Uri(adresse, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal("application/json", reponse.Content.Headers.ContentType?.MediaType);
        return JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static Projet ProjetPublie(string titre)
    {
        Projet projet = Projet.Creer(titre, "Résumé.", "Description.", DomaineProjet.Sante);
        projet.AjouterPhoto(new Uri("https://images.exemple.fr/sante.jpg"), "Le centre de santé");
        projet.Publier(Maintenant);
        return projet;
    }

    [Fact]
    public async Task Les_tests_utilisent_leur_propre_base_et_pas_la_base_locale()
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        string? chaine = scope.ServiceProvider.GetRequiredService<AsdmDbContext>().Database.GetConnectionString();

        // Garde-fou : la base de test est supprimée à la fin. Si c'était la base locale « Asdm », on la perdrait.
        Assert.Equal(
            new SqlConnectionStringBuilder(api.ChaineConnexion).InitialCatalog,
            new SqlConnectionStringBuilder(chaine).InitialCatalog);
        Assert.StartsWith("Asdm_Tests_", new SqlConnectionStringBuilder(chaine).InitialCatalog, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_liste_des_projets_est_du_json_avec_les_enums_en_texte()
    {
        Projet projet = ProjetPublie("Centre de santé de Djoiezi");
        await api.EnregistrerAsync(projet);

        JsonElement page = await LireJson("/api/projets?taille=50");

        JsonElement element = page.GetProperty("elements").EnumerateArray()
            .Single(e => e.GetProperty("id").GetGuid() == projet.Id);
        Assert.Equal("centre-de-sante-de-djoiezi", element.GetProperty("slug").GetString());
        Assert.Equal("Sante", element.GetProperty("domaine").GetString());
        Assert.Equal("Le centre de santé", element.GetProperty("photoPrincipale").GetProperty("texteAlternatif").GetString());
        Assert.Equal(1, page.GetProperty("numero").GetInt32());
    }

    [Fact]
    public async Task Une_fiche_projet_se_lit_par_son_adresse()
    {
        await api.EnregistrerAsync(ProjetPublie("Dispensaire de Hamavouna"));

        JsonElement fiche = await LireJson("/api/projets/dispensaire-de-hamavouna");

        Assert.Equal("Dispensaire de Hamavouna", fiche.GetProperty("titre").GetString());
        Assert.Equal(1, fiche.GetProperty("photos").GetArrayLength());
    }

    [Theory]
    [InlineData("/api/projets/n-existe-pas", HttpStatusCode.NotFound, "Ce projet n'existe pas.")]
    [InlineData("/api/actualites/n-existe-pas", HttpStatusCode.NotFound, "Cette actualité n'existe pas.")]
    [InlineData("/api/projets?taille=500", HttpStatusCode.BadRequest, "Une page contient entre 1 et 50 éléments.")]
    [InlineData("/api/actualites?page=0", HttpStatusCode.BadRequest, "Le numéro de page commence à 1.")]
    public async Task Les_erreurs_prevues_sont_au_format_problem_details(string adresse, HttpStatusCode attendu, string message)
    {
        HttpResponseMessage reponse = await _http.GetAsync(new Uri(adresse, UriKind.Relative));

        Assert.Equal(attendu, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
        JsonElement probleme = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal((int)attendu, probleme.GetProperty("status").GetInt32());
        Assert.Equal(message, probleme.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Un_parametre_illisible_est_une_erreur_400_et_non_500()
    {
        HttpResponseMessage reponse = await _http.GetAsync(new Uri("/api/projets?page=abc", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Une_actualite_publiee_apparait_tout_de_suite_malgre_le_cache()
    {
        await LireJson("/api/actualites?taille=50"); // la liste est maintenant en cache

        Actualite actualite = Actualite.Creer("Arrivée du matériel scolaire", "Les cartons sont arrivés à Fomboni.");
        actualite.Publier(Maintenant);
        await api.EnregistrerAsync(actualite); // EF Core vide le cache « actualites »

        JsonElement page = await LireJson("/api/actualites?taille=50");
        Assert.Contains(page.GetProperty("elements").EnumerateArray(), e => e.GetProperty("id").GetGuid() == actualite.Id);
    }

    [Fact]
    public async Task Les_campagnes_viennent_du_cache_tant_que_rien_ne_passe_par_EF_Core()
    {
        Campagne campagne = Campagne.Creer(
            TypeCampagne.CagnotteProjet, "Cagnotte du dispensaire", "Description.", "https://www.helloasso.com/associations/asdm/c", 2000);
        await api.EnregistrerAsync(campagne);
        Assert.Contains("Cagnotte du dispensaire", await NomsDesCampagnes());

        // 1. Modification en SQL brut : EF Core ne la voit pas passer, le cache n'est pas vidé.
        //    L'API renvoie donc encore l'ancien nom : preuve que la réponse vient de la mémoire, pas de la base.
        await api.ExecuterSqlAsync($"UPDATE Campagnes SET Nom = 'Nom changé en SQL' WHERE Id = {campagne.Id}");
        Assert.Contains("Cagnotte du dispensaire", await NomsDesCampagnes());

        // 2. Une modification par EF Core (comme le feront l'admin et HelloAsso) vide le cache : la base est relue.
        await api.EnregistrerAsync(Campagne.Creer(
            TypeCampagne.Don, "Une autre campagne", "Description.", "https://www.helloasso.com/associations/asdm/d", null));
        Assert.Contains("Nom changé en SQL", await NomsDesCampagnes());
    }

    private async Task<string?[]> NomsDesCampagnes() =>
        [.. (await LireJson("/api/campagnes")).EnumerateArray().Select(c => c.GetProperty("nom").GetString())];

    [Fact]
    public async Task Le_site_de_l_ASDM_peut_lire_l_API_mais_pas_un_autre_site()
    {
        async Task<string?> OrigineAutorisee(string origine)
        {
            using HttpRequestMessage requete = new(HttpMethod.Get, "/api/campagnes");
            requete.Headers.Add("Origin", origine);
            HttpResponseMessage reponse = await _http.SendAsync(requete);
            return reponse.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? valeurs)
                ? valeurs.Single()
                : null;
        }

        Assert.Equal(ApiDeTest.OrigineSite, await OrigineAutorisee(ApiDeTest.OrigineSite));
        Assert.Null(await OrigineAutorisee("https://site-pirate.example"));
    }

    [Fact]
    public async Task La_documentation_OpenAPI_decrit_les_endpoints()
    {
        JsonElement document = await LireJson("/openapi/v1.json");

        string[] chemins = [.. document.GetProperty("paths").EnumerateObject().Select(p => p.Name)];
        Assert.Equal(
            ["/api/actualites", "/api/actualites/{slug}", "/api/campagnes", "/api/contact", "/api/projets", "/api/projets/{slug}"],
            chemins.Where(c => !c.StartsWith("/api/admin", StringComparison.Ordinal) && !c.StartsWith("/api/auth", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal));
        Assert.Contains("/api/auth/connexion", chemins);
        Assert.Contains("/api/admin/messages", chemins);
        Assert.Contains("/api/admin/projets/{id}/photos", chemins);
        Assert.Equal("API de l'ASDM", document.GetProperty("info").GetProperty("title").GetString());
    }

    [Fact]
    public async Task Le_point_de_controle_repond()
    {
        JsonElement sante = await LireJson("/health");

        Assert.Equal("ok", sante.GetProperty("statut").GetString());
    }
}