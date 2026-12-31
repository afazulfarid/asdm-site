using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Asdm.Api.Taches;
using Asdm.Application.Abstractions;
using Asdm.Domain.Contact;
using Asdm.Infrastructure.Persistance;

using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Http;

/// <summary>
/// Le formulaire de contact de bout en bout : envoi public, anti-spam, e-mail au bureau, lecture dans l'espace admin,
/// et suppression automatique (RGPD).
/// </summary>
public class ContactTests(ApiDeTest api) : IClassFixture<ApiDeTest>
{
    private readonly HttpClient _http = api.CreateClient();

    /// <summary>Un message valide, avec un texte unique pour le retrouver parmi ceux des autres tests.</summary>
    private static object Message(string texte, string? siteWeb = null, string email = "fatima@exemple.fr") => new
    {
        nom = "Fatima",
        email,
        sujet = "Partenariat",
        message = texte,
        siteWeb,
    };

    private static string TexteUnique() => $"Bonjour, notre entreprise souhaite vous aider. ({Guid.NewGuid():N})";

    private async Task<HttpResponseMessage> EnvoyerAdmin(HttpMethod methode, string adresse, string jeton)
    {
        using HttpRequestMessage requete = new(methode, adresse);
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return await _http.SendAsync(requete);
    }

    private async Task<JsonElement?> TrouverDansAdmin(string jeton, string texte)
    {
        HttpResponseMessage reponse = await EnvoyerAdmin(HttpMethod.Get, "/api/admin/messages?taille=50", jeton);
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        JsonElement page = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement.Clone();
        foreach (JsonElement message in page.GetProperty("elements").EnumerateArray())
        {
            if (message.GetProperty("message").GetString() == texte)
            {
                return message;
            }
        }

        return null;
    }

    [Fact]
    public async Task Un_message_valide_est_enregistre_et_le_bureau_recoit_un_email()
    {
        string texte = TexteUnique();

        HttpResponseMessage reponse = await _http.PostAsJsonAsync("/api/contact", Message(texte));

        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        // L'e-mail part vers l'adresse du bureau (appsettings.json), et « Répondre » vise le visiteur.
        EmailSortant email = Assert.Single(api.Emails.Tous, e => e.Corps.Contains(texte, StringComparison.Ordinal));
        Assert.Equal("association.asdm@gmail.com", email.Destinataire);
        Assert.Equal("fatima@exemple.fr", email.RepondreA);

        // Le bureau le voit dans l'espace admin, non lu.
        string jeton = await api.JetonBureauAsync(_http);
        JsonElement? vu = await TrouverDansAdmin(jeton, texte);
        Assert.NotNull(vu);
        Assert.Equal("Partenariat", vu.Value.GetProperty("sujet").GetString());
        Assert.False(vu.Value.GetProperty("estLu").GetBoolean());
    }

    [Fact]
    public async Task Une_saisie_invalide_est_refusee_avec_un_message_clair()
    {
        HttpResponseMessage reponse = await _http.PostAsJsonAsync("/api/contact", Message(TexteUnique(), email: "pas-un-email"));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        JsonElement probleme = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement;
        Assert.StartsWith("Cette adresse e-mail n'est pas valide", probleme.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_sujet_inconnu_est_refuse()
    {
        HttpResponseMessage reponse = await _http.PostAsJsonAsync("/api/contact", new
        {
            nom = "Robot",
            email = "robot@exemple.fr",
            sujet = "Casino",
            message = TexteUnique(),
        });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_robot_qui_remplit_le_champ_piege_croit_avoir_reussi_mais_rien_n_est_garde()
    {
        string texte = TexteUnique();

        HttpResponseMessage reponse = await _http.PostAsJsonAsync("/api/contact", Message(texte, siteWeb: "https://spam.example"));

        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);
        Assert.DoesNotContain(api.Emails.Tous, e => e.Corps.Contains(texte, StringComparison.Ordinal));
        Assert.Null(await TrouverDansAdmin(await api.JetonBureauAsync(_http), texte));
    }

    [Fact]
    public async Task Trop_de_messages_depuis_la_meme_adresse_sont_refuses_avec_429()
    {
        // Une API à part, avec une limite de 2 messages : la limite des autres tests n'est pas touchée.
        await using var apiStricte = api.WithWebHostBuilder(b => b.UseSetting("Contact:EnvoisParFenetre", "2"));
        HttpClient http = apiStricte.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsJsonAsync("/api/contact", Message(TexteUnique()))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsJsonAsync("/api/contact", Message(TexteUnique()))).StatusCode);
        HttpResponseMessage troisieme = await http.PostAsJsonAsync("/api/contact", Message(TexteUnique()));

        Assert.Equal(HttpStatusCode.TooManyRequests, troisieme.StatusCode);
    }

    [Fact]
    public async Task La_liste_des_messages_est_reservee_au_bureau()
    {
        HttpResponseMessage reponse = await _http.GetAsync(new Uri("/api/admin/messages", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Le_bureau_marque_un_message_comme_lu_puis_le_supprime()
    {
        string texte = TexteUnique();
        await _http.PostAsJsonAsync("/api/contact", Message(texte));
        string jeton = await api.JetonBureauAsync(_http);
        string id = (await TrouverDansAdmin(jeton, texte))!.Value.GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.NoContent, (await EnvoyerAdmin(HttpMethod.Post, $"/api/admin/messages/{id}/lecture", jeton)).StatusCode);
        Assert.True((await TrouverDansAdmin(jeton, texte))!.Value.GetProperty("estLu").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await EnvoyerAdmin(HttpMethod.Delete, $"/api/admin/messages/{id}", jeton)).StatusCode);
        Assert.Null(await TrouverDansAdmin(jeton, texte));
        Assert.Equal(HttpStatusCode.NotFound, (await EnvoyerAdmin(HttpMethod.Delete, $"/api/admin/messages/{id}", jeton)).StatusCode);
    }

    [Fact]
    public async Task Le_tableau_de_bord_et_le_badge_comptent_les_messages_non_lus()
    {
        string jeton = await api.JetonBureauAsync(_http);
        int avant = (await LireJson(await EnvoyerAdmin(HttpMethod.Get, "/api/admin/messages/non-lus", jeton))).GetProperty("nombre").GetInt32();

        string texte = TexteUnique();
        await _http.PostAsJsonAsync("/api/contact", Message(texte));

        JsonElement badge = await LireJson(await EnvoyerAdmin(HttpMethod.Get, "/api/admin/messages/non-lus", jeton));
        Assert.Equal(avant + 1, badge.GetProperty("nombre").GetInt32());

        JsonElement tableau = await LireJson(await EnvoyerAdmin(HttpMethod.Get, "/api/admin/tableau-de-bord", jeton));
        Assert.Equal(avant + 1, tableau.GetProperty("messagesNonLus").GetInt32());
        Assert.Contains(tableau.GetProperty("derniersMessages").EnumerateArray(), m => m.GetProperty("message").GetString() == texte);
    }

    [Fact]
    public async Task Le_tableau_de_bord_est_reserve_au_bureau()
    {
        HttpResponseMessage reponse = await _http.GetAsync(new Uri("/api/admin/tableau-de-bord", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    private static async Task<JsonElement> LireJson(HttpResponseMessage reponse)
    {
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        return JsonDocument.Parse(await reponse.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    [Fact]
    public async Task La_tache_planifiee_supprime_les_messages_de_plus_d_un_an_et_garde_les_autres()
    {
        DateTimeOffset maintenant = DateTimeOffset.UtcNow;
        MessageContact ancien = MessageContact.Recevoir(
            "Ali", "ali@exemple.fr", SujetContact.Information, "Un message de l'an dernier.", maintenant.AddDays(-400));
        MessageContact recent = MessageContact.Recevoir(
            "Ali", "ali@exemple.fr", SujetContact.Information, "Un message de la semaine.", maintenant.AddDays(-7));
        await api.EnregistrerAsync(ancien, recent);

        // On déclenche un passage de la tâche, sans attendre 24 heures.
        SuppressionMessagesExpires tache = api.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>()
            .OfType<SuppressionMessagesExpires>()
            .Single();
        await tache.ExecuterUneFoisAsync(CancellationToken.None);

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        AsdmDbContext db = scope.ServiceProvider.GetRequiredService<AsdmDbContext>();
        Assert.False(await db.MessagesContact.AnyAsync(m => m.Id == ancien.Id));
        Assert.True(await db.MessagesContact.AnyAsync(m => m.Id == recent.Id));
    }
}