using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Asdm.Api.IntegrationTests.Http;

/// <summary>
/// Connexion du bureau (authentification) et droits sur l'espace admin (autorisation), de bout en bout.
/// </summary>
public class EspaceAdminTests(ApiDeTest api) : IClassFixture<ApiDeTest>
{
    private static readonly byte[] UnJpeg = [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[200]];

    private readonly HttpClient _http = api.CreateClient();

    private static string NouvelEmail() => $"membre-{Guid.NewGuid():N}@exemple.fr";

    private async Task<HttpResponseMessage> SeConnecter(string email, string motDePasse, string? code = null) =>
        await _http.PostAsJsonAsync("/api/auth/connexion", new { email, motDePasse, code });

    private static async Task<JsonElement> Json(HttpResponseMessage reponse) =>
        JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement.Clone();

    private static async Task<string> Jeton(HttpResponseMessage reponse, string propriete = "accessToken")
    {
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        return (await Json(reponse)).GetProperty(propriete).GetString()!;
    }

    private async Task<HttpResponseMessage> Envoyer(HttpMethod methode, string adresse, string jeton, HttpContent? contenu = null)
    {
        using HttpRequestMessage requete = new(methode, adresse) { Content = contenu };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return await _http.SendAsync(requete);
    }

    /// <summary>
    /// Le parcours d'un nouveau membre : mot de passe, configuration de l'application d'authentification,
    /// puis reconnexion avec le code. Renvoie la réponse de connexion (les jetons) et la clé.
    /// </summary>
    private async Task<(HttpResponseMessage Connexion, string Cle, string MotDePasse, string Email)> MembreVerifie()
    {
        string email = NouvelEmail();
        string motDePasse = await api.CreerCompteAsync(email);

        string jetonSimple = await Jeton(await SeConnecter(email, motDePasse));
        JsonElement config = await Json(await Envoyer(HttpMethod.Get, "/api/auth/double-authentification", jetonSimple));
        string cle = config.GetProperty("cle").GetString()!;

        // Le code de la tranche précédente pour l'activation, celui de maintenant pour la connexion :
        // un code ne doit pas resservir.
        HttpResponseMessage activation = await Envoyer(HttpMethod.Post, "/api/auth/double-authentification", jetonSimple,
            JsonContent.Create(new { code = CodeApplication.Calculer(cle, DateTimeOffset.UtcNow.AddSeconds(-30)) }));
        Assert.Equal(HttpStatusCode.OK, activation.StatusCode);

        HttpResponseMessage connexion = await SeConnecter(email, motDePasse, CodeApplication.Calculer(cle, DateTimeOffset.UtcNow));
        return (connexion, cle, motDePasse, email);
    }

    [Fact]
    public async Task Sans_jeton_l_espace_admin_repond_401()
    {
        HttpResponseMessage reponse = await _http.GetAsync(new Uri("/api/admin/projets", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/register")]
    [InlineData("/register")]
    public async Task Personne_ne_peut_se_creer_un_compte_depuis_internet(string adresse)
    {
        HttpResponseMessage reponse = await _http.PostAsJsonAsync(adresse, new { email = NouvelEmail(), password = "un-mot-de-passe-long" });

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    [Fact]
    public async Task Le_message_d_erreur_ne_revele_pas_si_le_compte_existe()
    {
        string email = NouvelEmail();
        await api.CreerCompteAsync(email);

        JsonElement mauvaisMotDePasse = await Json(await SeConnecter(email, "pas-le-bon-mot-de-passe"));
        JsonElement compteInconnu = await Json(await SeConnecter(NouvelEmail(), "pas-le-bon-mot-de-passe"));

        Assert.Equal("Adresse e-mail ou mot de passe incorrect.", mauvaisMotDePasse.GetProperty("detail").GetString());
        Assert.Equal(mauvaisMotDePasse.GetProperty("detail").GetString(), compteInconnu.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Avec_le_mot_de_passe_seul_on_peut_configurer_la_double_authentification_mais_pas_modifier_le_site()
    {
        string email = NouvelEmail();
        string jeton = await Jeton(await SeConnecter(email, await api.CreerCompteAsync(email)));

        JsonElement profil = await Json(await Envoyer(HttpMethod.Get, "/api/auth/moi", jeton));
        HttpResponseMessage config = await Envoyer(HttpMethod.Get, "/api/auth/double-authentification", jeton);
        HttpResponseMessage admin = await Envoyer(HttpMethod.Get, "/api/admin/projets", jeton);

        Assert.Equal(email, profil.GetProperty("email").GetString());
        Assert.False(profil.GetProperty("sessionVerifiee").GetBoolean());
        Assert.StartsWith("otpauth://totp/", (await Json(config)).GetProperty("adresseApplication").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Forbidden, admin.StatusCode); // connu, mais pas autorisé
    }

    [Fact]
    public async Task Une_fois_activee_le_code_est_demande_et_la_cle_n_est_plus_jamais_redonnee()
    {
        (HttpResponseMessage connexion, _, string motDePasse, string email) = await MembreVerifie();
        string jeton = await Jeton(connexion);

        JsonElement sansCode = await Json(await SeConnecter(email, motDePasse));
        JsonElement mauvaisCode = await Json(await SeConnecter(email, motDePasse, "000000"));
        JsonElement config = await Json(await Envoyer(HttpMethod.Get, "/api/auth/double-authentification", jeton));

        Assert.True(sansCode.GetProperty("codeRequis").GetBoolean());
        Assert.True(mauvaisCode.GetProperty("codeRequis").GetBoolean());
        Assert.True(config.GetProperty("active").GetBoolean());
        Assert.Equal(JsonValueKind.Null, config.GetProperty("cle").ValueKind);
    }

    [Fact]
    public async Task Un_compte_sans_le_role_bureau_n_a_pas_acces_meme_avec_la_double_authentification()
    {
        string email = NouvelEmail();
        string motDePasse = await api.CreerCompteAsync(email, bureau: false);
        string jetonSimple = await Jeton(await SeConnecter(email, motDePasse));
        string cle = (await Json(await Envoyer(HttpMethod.Get, "/api/auth/double-authentification", jetonSimple))).GetProperty("cle").GetString()!;
        await Envoyer(HttpMethod.Post, "/api/auth/double-authentification", jetonSimple,
            JsonContent.Create(new { code = CodeApplication.Calculer(cle, DateTimeOffset.UtcNow.AddSeconds(-30)) }));

        string jeton = await Jeton(await SeConnecter(email, motDePasse, CodeApplication.Calculer(cle, DateTimeOffset.UtcNow)));
        HttpResponseMessage admin = await Envoyer(HttpMethod.Get, "/api/admin/projets", jeton);

        Assert.Equal(HttpStatusCode.Forbidden, admin.StatusCode);
    }

    [Fact]
    public async Task Cinq_essais_rates_bloquent_le_compte_meme_pour_le_bon_mot_de_passe()
    {
        string email = NouvelEmail();
        string motDePasse = await api.CreerCompteAsync(email);

        for (int essai = 0; essai < 5; essai++)
        {
            await SeConnecter(email, "pas-le-bon-mot-de-passe");
        }

        JsonElement reponse = await Json(await SeConnecter(email, motDePasse));

        Assert.StartsWith("Trop d'essais incorrects", reponse.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Le_bureau_cree_illustre_et_publie_un_projet_qui_apparait_sur_le_site()
    {
        string jeton = await Jeton((await MembreVerifie()).Connexion);

        // 1. Créer le brouillon
        HttpResponseMessage creation = await Envoyer(HttpMethod.Post, "/api/admin/projets", jeton, JsonContent.Create(new
        {
            titre = "Un puits pour le village",
            resume = "De l'eau potable toute l'année.",
            description = "Le chantier commence en mars.",
            domaine = "EauEtAssainissement",
        }));
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        string id = (await Json(creation)).GetProperty("id").GetString()!;

        // 2. Téléverser une photo (formulaire multipart, comme un navigateur)
        using MultipartFormDataContent formulaire = new()
        {
            { new ByteArrayContent(UnJpeg) { Headers = { ContentType = new MediaTypeHeaderValue("image/jpeg") } }, "fichier", "IMG_0042.jpg" },
            { new StringContent("Les villageois devant le puits"), "texteAlternatif" },
        };
        HttpResponseMessage photo = await Envoyer(HttpMethod.Post, $"/api/admin/projets/{id}/photos", jeton, formulaire);
        Assert.Equal(HttpStatusCode.Created, photo.StatusCode);

        // 3. Publier
        HttpResponseMessage publication = await Envoyer(HttpMethod.Post, $"/api/admin/projets/{id}/publication", jeton);
        Assert.Equal(HttpStatusCode.NoContent, publication.StatusCode);

        // 4. Le site public le montre, avec la photo renommée et servie par l'API
        JsonElement fiche = await Json(await _http.GetAsync(new Uri("/api/projets/un-puits-pour-le-village", UriKind.Relative)));
        string adressePhoto = fiche.GetProperty("photos")[0].GetProperty("url").GetString()!;
        Assert.StartsWith(ApiDeTest.UrlPhotos, adressePhoto, StringComparison.Ordinal);
        Assert.DoesNotContain("IMG_0042", adressePhoto, StringComparison.Ordinal);
        Assert.EndsWith(".jpg", adressePhoto, StringComparison.Ordinal);

        HttpResponseMessage fichier = await _http.GetAsync(new Uri(new Uri(adressePhoto).AbsolutePath, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, fichier.StatusCode);
        Assert.Equal("image/jpeg", fichier.Content.Headers.ContentType?.MediaType);
        Assert.True(fichier.Headers.CacheControl?.Public);
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_une_photo_est_refuse()
    {
        string jeton = await Jeton((await MembreVerifie()).Connexion);
        HttpResponseMessage creation = await Envoyer(HttpMethod.Post, "/api/admin/projets", jeton, JsonContent.Create(new
        {
            titre = $"Projet {Guid.NewGuid():N}",
            resume = "Résumé.",
            description = "Description.",
            domaine = "Education",
        }));
        string id = (await Json(creation)).GetProperty("id").GetString()!;

        using MultipartFormDataContent formulaire = new()
        {
            { new ByteArrayContent("<script>alert(1)</script>"u8.ToArray()), "fichier", "photo.jpg" },
            { new StringContent("Une photo"), "texteAlternatif" },
        };
        HttpResponseMessage reponse = await Envoyer(HttpMethod.Post, $"/api/admin/projets/{id}/photos", jeton, formulaire);

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("Ce fichier n'est pas une photo JPEG, PNG ou WebP.", (await Json(reponse)).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Le_renouvellement_garde_la_preuve_de_double_authentification()
    {
        HttpResponseMessage connexion = (await MembreVerifie()).Connexion;
        string renouvellement = await Jeton(connexion, "refreshToken");

        HttpResponseMessage reponse = await _http.PostAsJsonAsync("/api/auth/renouvellement", new { jetonRenouvellement = renouvellement });
        string nouveauJeton = await Jeton(reponse);
        HttpResponseMessage admin = await Envoyer(HttpMethod.Get, "/api/admin/projets", nouveauJeton);
        HttpResponseMessage faux = await _http.PostAsJsonAsync("/api/auth/renouvellement", new { jetonRenouvellement = "n-importe-quoi" });

        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, faux.StatusCode);
    }

    [Fact]
    public async Task Le_site_peut_envoyer_des_requetes_authentifiees_mais_pas_un_autre_site()
    {
        HttpResponseMessage site = await PreVol(ApiDeTest.OrigineSite);
        HttpResponseMessage autre = await PreVol("https://site-malveillant.example");

        Assert.Equal(ApiDeTest.OrigineSite, site.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("authorization", string.Join(",", site.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
        Assert.False(autre.Headers.Contains("Access-Control-Allow-Origin"));

        async Task<HttpResponseMessage> PreVol(string origine)
        {
            using HttpRequestMessage requete = new(HttpMethod.Options, "/api/admin/projets");
            requete.Headers.Add("Origin", origine);
            requete.Headers.Add("Access-Control-Request-Method", "POST");
            requete.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
            return await _http.SendAsync(requete);
        }
    }
}