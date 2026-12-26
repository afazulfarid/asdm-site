using Asdm.Application.Commun;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Asdm.Api.Http;

/// <summary>Traduit le <see cref="Resultat"/> d'un cas d'usage en réponse HTTP.</summary>
/// <remarks>
/// Les erreurs suivent le format standard « Problem Details » (RFC 9457) :
/// un JSON avec <c>status</c>, <c>title</c> et <c>detail</c>, que n'importe quel client sait lire.
/// </remarks>
internal static class ReponsesHttp
{
    public static Results<Ok<T>, ProblemHttpResult> VersHttp<T>(Resultat<T> resultat) =>
        resultat.EstReussi ? TypedResults.Ok(resultat.Valeur!) : Probleme(resultat.Erreur!);

    public static Results<NoContent, ProblemHttpResult> VersHttp(Resultat resultat) =>
        resultat.EstReussi ? TypedResults.NoContent() : Probleme(resultat.Erreur!);

    public static ProblemHttpResult Probleme(Erreur erreur)
    {
        (int statut, string titre) = erreur.Type switch
        {
            TypeErreur.Validation => (StatusCodes.Status400BadRequest, "Demande invalide"),
            TypeErreur.Introuvable => (StatusCodes.Status404NotFound, "Introuvable"),
            TypeErreur.Conflit => (StatusCodes.Status409Conflict, "Conflit"),
            _ => throw new ArgumentOutOfRangeException(nameof(erreur), erreur.Type, "Type d'erreur inconnu."),
        };

        return TypedResults.Problem(detail: erreur.Message, statusCode: statut, title: titre);
    }
}