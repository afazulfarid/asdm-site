using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Asdm.Client.Data;
using Asdm.Client.Models;

namespace Asdm.Client.Api;

/// <summary>
/// Le seul endroit du site qui parle à l'API. Les pages appellent ces méthodes,
/// sans connaître les adresses ni le format JSON.
/// </summary>
public sealed class ApiAsdm(HttpClient http)
{
    /// <summary>12 cartes par page : 4 rangées de 3 sur grand écran.</summary>
    public const int TaillePage = 12;

    // Les mêmes règles que l'API : noms en camelCase, enums en texte.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<PageApi<ProjetResumeApi>> ListerProjetsAsync(int page) =>
        LireAsync<PageApi<ProjetResumeApi>>($"api/projets?page={page}&taille={TaillePage}");

    /// <returns><c>null</c> si le projet n'existe pas (ou n'est pas publié).</returns>
    public Task<ProjetDetailApi?> LireProjetAsync(string slug) =>
        LireOuRienAsync<ProjetDetailApi>($"api/projets/{Uri.EscapeDataString(slug)}");

    public Task<PageApi<ActualiteResumeApi>> ListerActualitesAsync(int page) =>
        LireAsync<PageApi<ActualiteResumeApi>>($"api/actualites?page={page}&taille={TaillePage}");

    /// <returns><c>null</c> si l'actualité n'existe pas (ou n'est pas publiée).</returns>
    public Task<ActualiteDetailApi?> LireActualiteAsync(string slug) =>
        LireOuRienAsync<ActualiteDetailApi>($"api/actualites/{Uri.EscapeDataString(slug)}");

    public Task<IReadOnlyList<CampagneApi>> ListerCampagnesAsync() =>
        LireAsync<IReadOnlyList<CampagneApi>>("api/campagnes");

    /// <summary>Envoie le formulaire de contact.</summary>
    /// <returns><c>null</c> si le message est bien arrivé, sinon le message d'erreur à afficher.</returns>
    public async Task<string?> EnvoyerMessageAsync(ContactFormulaire formulaire)
    {
        try
        {
            // On envoie seulement ce dont l'API a besoin (pas la case d'information, qui ne concerne que l'affichage).
            using HttpResponseMessage reponse = await http.PostAsJsonAsync("api/contact", new
            {
                formulaire.Nom,
                formulaire.Email,
                formulaire.Sujet,
                formulaire.Message,
                formulaire.SiteWeb,
            }, Json);

            if (reponse.IsSuccessStatusCode)
            {
                return null;
            }

            return reponse.StatusCode switch
            {
                HttpStatusCode.TooManyRequests =>
                    "Vous avez envoyé plusieurs messages en peu de temps. Patientez quelques minutes, puis réessayez.",
                HttpStatusCode.BadRequest => await DetailAsync(reponse) ?? "Vérifiez les champs du formulaire.",
                _ => $"Le message n'a pas pu être envoyé. Réessayez plus tard, ou écrivez-nous à {Association.Email}.",
            };
        }
        catch (HttpRequestException)
        {
            return "Le serveur ne répond pas. Vérifiez votre connexion internet, puis réessayez.";
        }
    }

    /// <summary>Le texte « detail » d'une réponse d'erreur (format Problem Details), s'il y en a un.</summary>
    private static async Task<string?> DetailAsync(HttpResponseMessage reponse)
    {
        try
        {
            JsonElement probleme = await reponse.Content.ReadFromJsonAsync<JsonElement>(Json);
            return probleme.ValueKind == JsonValueKind.Object && probleme.TryGetProperty("detail", out JsonElement detail)
                ? detail.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<T> LireAsync<T>(string adresse) =>
        await http.GetFromJsonAsync<T>(adresse, Json)
        ?? throw new JsonException($"Réponse vide de l'API pour {adresse}.");

    /// <summary>Une réponse 404 n'est pas une panne : le contenu n'existe pas, on renvoie <c>null</c>.</summary>
    private async Task<T?> LireOuRienAsync<T>(string adresse)
        where T : class
    {
        using HttpResponseMessage reponse = await http.GetAsync(adresse);
        if (reponse.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        reponse.EnsureSuccessStatusCode(); // toute autre erreur est une vraie panne
        return await reponse.Content.ReadFromJsonAsync<T>(Json);
    }
}