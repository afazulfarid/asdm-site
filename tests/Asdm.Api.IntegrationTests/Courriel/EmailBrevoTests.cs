using System.Net;
using System.Text.Json;

using Asdm.Application.Abstractions;
using Asdm.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Courriel;

/// <summary>
/// L'envoi par Brevo, SANS réseau : un faux gestionnaire HTTP capture la requête au lieu de l'envoyer,
/// et répond ce qu'on veut. On vérifie ainsi exactement ce qui partirait chez Brevo.
/// </summary>
public class EmailBrevoTests
{
    private sealed class FauxBrevo(HttpStatusCode statut) : HttpMessageHandler
    {
        public HttpRequestMessage? Requete { get; private set; }

        public string? Corps { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requete = request;
            Corps = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(statut);
        }
    }

    /// <summary>Les services de l'Infrastructure, avec une configuration en mémoire et le faux Brevo.</summary>
    private static ServiceProvider Services(FauxBrevo faux, string? cleApi = "cle-de-test")
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Brevo:CleApi"] = cleApi,
                ["Brevo:EmailExpediteur"] = "site@asdm-monimoimdji.fr",
            })
            .Build();

        ServiceCollection services = new();
        services.AddSingleton(configuration);
        services.AddLogging();
        services.AddInfrastructure("Server=inutile;Database=inutile");
        // Tous les clients HTTP de l'usine passent par le faux gestionnaire : rien ne sort sur internet.
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => faux));
        return services.BuildServiceProvider();
    }

    private static readonly EmailSortant UnEmail = new(
        "association.asdm@gmail.com", "[Site ASDM] Nouveau message : Don", "Bonjour !", RepondreA: "fatima@exemple.fr");

    [Fact]
    public async Task L_email_part_chez_Brevo_avec_la_cle_et_le_bon_format()
    {
        FauxBrevo faux = new(HttpStatusCode.Created);
        await using ServiceProvider services = Services(faux);
        await using AsyncServiceScope scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IEmailSender>().EnvoyerAsync(UnEmail, CancellationToken.None);

        Assert.Equal(HttpMethod.Post, faux.Requete?.Method);
        Assert.Equal(new Uri("https://api.brevo.com/v3/smtp/email"), faux.Requete?.RequestUri);
        Assert.Equal("cle-de-test", Assert.Single(faux.Requete!.Headers.GetValues("api-key")));

        JsonElement corps = JsonDocument.Parse(faux.Corps!).RootElement;
        Assert.Equal("site@asdm-monimoimdji.fr", corps.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("association.asdm@gmail.com", corps.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal("fatima@exemple.fr", corps.GetProperty("replyTo").GetProperty("email").GetString());
        Assert.Equal("[Site ASDM] Nouveau message : Don", corps.GetProperty("subject").GetString());
        Assert.Equal("Bonjour !", corps.GetProperty("textContent").GetString());
    }

    [Fact]
    public async Task Un_refus_de_Brevo_devient_une_exception()
    {
        // Le cas d'usage rattrape cette exception : le message reste enregistré dans l'espace admin.
        FauxBrevo faux = new(HttpStatusCode.Unauthorized);
        await using ServiceProvider services = Services(faux);
        await using AsyncServiceScope scope = services.CreateAsyncScope();

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            scope.ServiceProvider.GetRequiredService<IEmailSender>().EnvoyerAsync(UnEmail, CancellationToken.None));
    }

    [Fact]
    public async Task Sans_cle_d_API_rien_ne_part_sur_le_reseau()
    {
        FauxBrevo faux = new(HttpStatusCode.Created);
        await using ServiceProvider services = Services(faux, cleApi: null);
        await using AsyncServiceScope scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IEmailSender>().EnvoyerAsync(UnEmail, CancellationToken.None);

        Assert.Null(faux.Requete);
    }
}