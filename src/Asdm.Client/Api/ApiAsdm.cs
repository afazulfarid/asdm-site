using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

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