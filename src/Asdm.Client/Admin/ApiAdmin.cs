using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Asdm.Client.Api;

namespace Asdm.Client.Admin;

/// <summary>
/// Les appels de l'espace admin. Chaque requête porte le jeton d'accès (« Authorization: Bearer … »).
/// </summary>
/// <remarks>
/// Le jeton d'accès ne vit que 30 minutes. Quand l'API répond 401, on l'échange une fois contre un neuf
/// avec le jeton de renouvellement, puis on rejoue la requête : le bureau n'est pas déconnecté en pleine saisie.
/// Si le renouvellement échoue aussi (12 h écoulées, compte réinitialisé…), la session est fermée.
/// </remarks>
public sealed class ApiAdmin(HttpClient http, SessionBureau session)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private Task<bool>? _renouvellement;

    // ---------- Connexion ----------

    public async Task<ResultatConnexion> SeConnecterAsync(string email, string motDePasse, string? code, string? codeSecours)
    {
        using HttpResponseMessage reponse = await http.PostAsJsonAsync(
            "api/auth/connexion", new { email, motDePasse, code, codeSecours }, Json);

        if (reponse.IsSuccessStatusCode)
        {
            await session.EnregistrerAsync((await reponse.Content.ReadFromJsonAsync<JetonsApi>(Json))!);
            return new ResultatConnexion(true, false, null);
        }

        JsonElement probleme = await LireProblemeAsync(reponse);
        bool codeRequis = probleme.TryGetProperty("codeRequis", out JsonElement c) && c.ValueKind == JsonValueKind.True;
        return new ResultatConnexion(false, codeRequis, Message(probleme, "La connexion a échoué."));
    }

    public Task SeDeconnecterAsync() => session.EffacerAsync();

    /// <returns><c>null</c> si personne n'est connecté (ou si la session a expiré).</returns>
    public async Task<ProfilApi?> LireProfilAsync()
    {
        if (await session.LireAsync() is null)
        {
            return null;
        }

        using HttpResponseMessage reponse = await EnvoyerAsync(HttpMethod.Get, "api/auth/moi");
        return reponse.IsSuccessStatusCode ? await reponse.Content.ReadFromJsonAsync<ProfilApi>(Json) : null;
    }

    public Task<ConfigurationDoubleAuthentificationApi> PreparerDoubleAuthentificationAsync() =>
        LireAsync<ConfigurationDoubleAuthentificationApi>("api/auth/double-authentification");

    public async Task<(IReadOnlyList<string>? Codes, string? Erreur)> ActiverDoubleAuthentificationAsync(string code)
    {
        using HttpResponseMessage reponse = await EnvoyerAsync(HttpMethod.Post, "api/auth/double-authentification", new { code });
        return reponse.IsSuccessStatusCode
            ? ((await reponse.Content.ReadFromJsonAsync<CodesDeSecoursApi>(Json))!.Codes, null)
            : (null, Message(await LireProblemeAsync(reponse), "Activation impossible."));
    }

    public Task<Reponse> ChangerMotDePasseAsync(string actuel, string nouveau) =>
        ActionAsync(HttpMethod.Post, "api/auth/mot-de-passe", new { actuel, nouveau });

    // ---------- Projets ----------

    public Task<IReadOnlyList<ProjetAdminResumeApi>> ListerProjetsAsync() =>
        LireAsync<IReadOnlyList<ProjetAdminResumeApi>>("api/admin/projets");

    public Task<ProjetAdminApi> LireProjetAsync(Guid id) => LireAsync<ProjetAdminApi>($"api/admin/projets/{id}");

    public Task<Reponse> CreerProjetAsync(ProjetSaisi saisie) => ActionAsync(HttpMethod.Post, "api/admin/projets", saisie);

    public Task<Reponse> ModifierProjetAsync(Guid id, ProjetSaisi saisie) => ActionAsync(HttpMethod.Put, $"api/admin/projets/{id}", saisie);

    public Task<Reponse> SupprimerProjetAsync(Guid id) => ActionAsync(HttpMethod.Delete, $"api/admin/projets/{id}");

    public Task<Reponse> PublierProjetAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/projets/{id}/publication");

    public Task<Reponse> ArchiverProjetAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/projets/{id}/archivage");

    public async Task<Reponse> AjouterPhotoAsync(Guid projetId, Stream fichier, string typeContenu, string nomFichier, string texteAlternatif)
    {
        // Le contenu est relu à chaque essai (rejeu après renouvellement du jeton) : on le garde en mémoire.
        using MemoryStream copie = new();
        await fichier.CopyToAsync(copie);
        byte[] octets = copie.ToArray();

        return await ActionAsync(HttpMethod.Post, $"api/admin/projets/{projetId}/photos", contenu: () =>
        {
            ByteArrayContent partieFichier = new(octets);
            partieFichier.Headers.ContentType = new MediaTypeHeaderValue(typeContenu);
            return new MultipartFormDataContent
            {
                { partieFichier, "fichier", nomFichier },
                { new StringContent(texteAlternatif), "texteAlternatif" },
            };
        });
    }

    public Task<Reponse> RetirerPhotoAsync(Guid projetId, Guid photoId) =>
        ActionAsync(HttpMethod.Delete, $"api/admin/projets/{projetId}/photos/{photoId}");

    public Task<Reponse> DeplacerPhotoAsync(Guid projetId, Guid photoId, int position) =>
        ActionAsync(HttpMethod.Put, $"api/admin/projets/{projetId}/photos/{photoId}/position", new { position });

    // ---------- Actualités ----------

    public Task<IReadOnlyList<ActualiteAdminResumeApi>> ListerActualitesAsync() =>
        LireAsync<IReadOnlyList<ActualiteAdminResumeApi>>("api/admin/actualites");

    public Task<ActualiteAdminApi> LireActualiteAsync(Guid id) => LireAsync<ActualiteAdminApi>($"api/admin/actualites/{id}");

    public Task<Reponse> CreerActualiteAsync(ActualiteSaisie saisie) => ActionAsync(HttpMethod.Post, "api/admin/actualites", saisie);

    public Task<Reponse> ModifierActualiteAsync(Guid id, ActualiteSaisie saisie) => ActionAsync(HttpMethod.Put, $"api/admin/actualites/{id}", saisie);

    public Task<Reponse> SupprimerActualiteAsync(Guid id) => ActionAsync(HttpMethod.Delete, $"api/admin/actualites/{id}");

    public Task<Reponse> PublierActualiteAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/actualites/{id}/publication");

    public Task<Reponse> ArchiverActualiteAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/actualites/{id}/archivage");

    // ---------- Campagnes HelloAsso ----------

    public Task<IReadOnlyList<CampagneAdminApi>> ListerCampagnesAsync() =>
        LireAsync<IReadOnlyList<CampagneAdminApi>>("api/admin/campagnes");

    public Task<Reponse> CreerCampagneAsync(CampagneSaisie saisie) => ActionAsync(HttpMethod.Post, "api/admin/campagnes", saisie);

    public Task<Reponse> ModifierCampagneAsync(Guid id, CampagneSaisie saisie) => ActionAsync(HttpMethod.Put, $"api/admin/campagnes/{id}", saisie);

    public Task<Reponse> MettreCampagneEnAvantAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/campagnes/{id}/mise-en-avant");

    public Task<Reponse> CloturerCampagneAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/campagnes/{id}/cloture");

    // ---------- Tableau de bord ----------

    public Task<TableauDeBordApi> LireTableauDeBordAsync() => LireAsync<TableauDeBordApi>("api/admin/tableau-de-bord");

    // ---------- Messages de contact ----------

    public const int TailleMessages = 20;

    public Task<PageApi<MessageContactApi>> ListerMessagesAsync(int page) =>
        LireAsync<PageApi<MessageContactApi>>($"api/admin/messages?page={page}&taille={TailleMessages}");

    public async Task<int> CompterMessagesNonLusAsync() =>
        (await LireAsync<NombreMessagesApi>("api/admin/messages/non-lus")).Nombre;

    public Task<Reponse> MarquerMessageLuAsync(Guid id) => ActionAsync(HttpMethod.Post, $"api/admin/messages/{id}/lecture");

    public Task<Reponse> SupprimerMessageAsync(Guid id) => ActionAsync(HttpMethod.Delete, $"api/admin/messages/{id}");

    // ---------- Mécanique commune ----------

    private async Task<T> LireAsync<T>(string adresse)
    {
        using HttpResponseMessage reponse = await EnvoyerAsync(HttpMethod.Get, adresse);
        reponse.EnsureSuccessStatusCode(); // une erreur ici est une panne : le composant Chargement propose « Réessayer »
        return (await reponse.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private Task<Reponse> ActionAsync(HttpMethod methode, string adresse, object? corps = null) =>
        ActionAsync(methode, adresse, corps is null ? null : () => JsonContent.Create(corps, options: Json));

    private async Task<Reponse> ActionAsync(HttpMethod methode, string adresse, Func<HttpContent>? contenu)
    {
        try
        {
            using HttpResponseMessage reponse = await EnvoyerAsync(methode, adresse, contenu);
            if (reponse.IsSuccessStatusCode)
            {
                Guid? id = reponse.StatusCode == HttpStatusCode.Created
                    ? (await reponse.Content.ReadFromJsonAsync<IdentifiantApi>(Json))?.Id
                    : null;
                return new Reponse(true, null, id);
            }

            return new Reponse(false, reponse.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Votre session a expiré : reconnectez-vous.",
                HttpStatusCode.Forbidden => "Ce compte n'a pas le droit de faire cette modification.",
                HttpStatusCode.RequestEntityTooLarge => "Le fichier est trop lourd (5 Mo maximum).",
                _ => Message(await LireProblemeAsync(reponse), "L'action a échoué. Réessayez dans un instant."),
            });
        }
        catch (HttpRequestException)
        {
            return new Reponse(false, "Le serveur ne répond pas. Vérifiez votre connexion, puis réessayez.");
        }
    }

    private Task<HttpResponseMessage> EnvoyerAsync(HttpMethod methode, string adresse, object corps) =>
        EnvoyerAsync(methode, adresse, () => JsonContent.Create(corps, options: Json));

    private async Task<HttpResponseMessage> EnvoyerAsync(HttpMethod methode, string adresse, Func<HttpContent>? contenu = null)
    {
        HttpResponseMessage reponse = await EnvoyerUneFoisAsync(methode, adresse, contenu);
        if (reponse.StatusCode != HttpStatusCode.Unauthorized || !await RenouvelerAsync())
        {
            return reponse;
        }

        reponse.Dispose();
        return await EnvoyerUneFoisAsync(methode, adresse, contenu);
    }

    private async Task<HttpResponseMessage> EnvoyerUneFoisAsync(HttpMethod methode, string adresse, Func<HttpContent>? contenu)
    {
        using HttpRequestMessage requete = new(methode, adresse) { Content = contenu?.Invoke() };
        if (await session.LireAsync() is { } jetons)
        {
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetons.AccessToken);
        }

        return await http.SendAsync(requete);
    }

    /// <summary>Un seul renouvellement à la fois, même si plusieurs requêtes reçoivent 401 en même temps.</summary>
    private async Task<bool> RenouvelerAsync()
    {
        _renouvellement ??= RenouvelerUneFoisAsync();
        try
        {
            return await _renouvellement;
        }
        finally
        {
            _renouvellement = null;
        }
    }

    private async Task<bool> RenouvelerUneFoisAsync()
    {
        if (await session.LireAsync() is not { } jetons)
        {
            return false;
        }

        using HttpResponseMessage reponse = await http.PostAsJsonAsync(
            "api/auth/renouvellement", new { jetonRenouvellement = jetons.RefreshToken }, Json);
        if (!reponse.IsSuccessStatusCode)
        {
            await session.EffacerAsync(); // les pages protégées renvoient alors vers la connexion
            return false;
        }

        // Mêmes droits qu'avant : inutile de prévenir l'état de connexion.
        await session.EnregistrerAsync((await reponse.Content.ReadFromJsonAsync<JetonsApi>(Json))!, prevenir: false);
        return true;
    }

    private static async Task<JsonElement> LireProblemeAsync(HttpResponseMessage reponse)
    {
        try
        {
            return await reponse.Content.ReadFromJsonAsync<JsonElement>(Json);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string Message(JsonElement probleme, string parDefaut) =>
        probleme.ValueKind == JsonValueKind.Object && probleme.TryGetProperty("detail", out JsonElement detail)
            && detail.GetString() is { Length: > 0 } texte
            ? texte
            : parDefaut;
}