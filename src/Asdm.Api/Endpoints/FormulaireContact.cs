using Asdm.Application.Contact;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using static Asdm.Api.Http.ReponsesHttp;

namespace Asdm.Api.Endpoints;

/// <summary>Le seul endpoint public qui ÉCRIT en base : l'envoi d'un message par le formulaire de contact.</summary>
/// <remarks>
/// N'importe qui sur internet peut l'appeler, robots compris. Trois protections, du plus tôt au plus tard :
/// <list type="number">
/// <item>une requête de plus de 16 Ko est refusée avant même d'être lue ;</item>
/// <item>la limitation de débit refuse (429) les envois trop nombreux depuis une même adresse IP ;</item>
/// <item>le cas d'usage ignore les messages dont le champ piège à robots est rempli, puis valide la saisie.</item>
/// </list>
/// </remarks>
public static class FormulaireContact
{
    /// <summary>Nom de la règle de limitation de débit, déclarée dans Program.cs.</summary>
    public const string LimitationDebit = "contact";

    private const long TailleMaxRequete = 16 * 1024; // un message de 4 000 caractères tient largement

    public static IEndpointRouteBuilder MapFormulaireContact(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/contact", Envoyer)
            .WithTags("Contact")
            .WithName("EnvoyerMessageContact")
            .WithSummary("Envoie un message au bureau. Le message est enregistré, puis le bureau est prévenu par e-mail.")
            .RequireRateLimiting(LimitationDebit)
            .WithMetadata(new RequestSizeLimitAttribute(TailleMaxRequete));

        return app;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Envoyer(
        EnvoyerMessageCommande saisie, EnvoyerMessageContact cas, CancellationToken annulation) =>
        VersHttp(await cas.ExecuterAsync(saisie, annulation));
}