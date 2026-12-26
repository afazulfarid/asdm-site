using Asdm.Application.Actualites;
using Asdm.Application.Campagnes;
using Asdm.Application.Commun;
using Asdm.Application.Projets;

using Microsoft.AspNetCore.Http.HttpResults;

using static Asdm.Api.Http.ReponsesHttp;

namespace Asdm.Api.Endpoints;

/// <summary>
/// Les points d'accès (endpoints) publics, en lecture seule : ce que le site Blazor affiche aux visiteurs.
/// </summary>
/// <remarks>
/// Chaque endpoint fait trois choses, pas plus : lire la requête HTTP, appeler UN cas d'usage,
/// traduire son résultat en réponse HTTP. Aucune règle métier ici : elles sont dans le Domaine et l'Application.
/// Les endpoints de l'espace admin (créer, modifier, publier) arrivent au module 7, protégés par une connexion.
/// </remarks>
public static class ContenusPublics
{
    /// <summary>Taille de page si le site n'en précise pas : 12 cartes = 4 rangées de 3, ou 6 de 2.</summary>
    public const int TailleParDefaut = 12;

    public static IEndpointRouteBuilder MapContenusPublics(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder api = app.MapGroup("/api");

        RouteGroupBuilder projets = api.MapGroup("/projets").WithTags("Projets");
        projets.MapGet("", ListerProjets)
            .WithName(nameof(ListerProjets))
            .WithSummary("Les projets publiés, du plus récent au plus ancien, page par page.");
        projets.MapGet("/{slug}", LireProjet)
            .WithName(nameof(LireProjet))
            .WithSummary("La fiche complète d'un projet publié, avec ses photos dans l'ordre.");

        RouteGroupBuilder actualites = api.MapGroup("/actualites").WithTags("Actualités");
        actualites.MapGet("", ListerActualites)
            .WithName(nameof(ListerActualites))
            .WithSummary("Les actualités publiées, de la plus récente à la plus ancienne, page par page.");
        actualites.MapGet("/{slug}", LireActualite)
            .WithName(nameof(LireActualite))
            .WithSummary("Le texte complet d'une actualité publiée.");

        api.MapGet("/campagnes", ListerCampagnes)
            .WithTags("Campagnes")
            .WithName(nameof(ListerCampagnes))
            .WithSummary("Les campagnes HelloAsso en cours (la campagne à la une en premier), avec leur compteur.");

        return app;
    }

    // Les paramètres sont remplis automatiquement par ASP.NET Core :
    // « page » et « taille » depuis l'adresse (?page=2&taille=12), « slug » depuis le chemin,
    // le cas d'usage depuis l'injection de dépendances, et l'annulation si le visiteur ferme la page.

    private static async Task<Results<Ok<Page<ProjetResume>>, ProblemHttpResult>> ListerProjets(
        ConsulterProjets cas, CancellationToken annulation, int page = 1, int taille = TailleParDefaut) =>
        VersHttp(await cas.ListerAsync(page, taille, annulation));

    private static async Task<Results<Ok<ProjetDetail>, ProblemHttpResult>> LireProjet(
        string slug, ConsulterProjets cas, CancellationToken annulation) =>
        VersHttp(await cas.DetailAsync(slug, annulation));

    private static async Task<Results<Ok<Page<ActualiteResume>>, ProblemHttpResult>> ListerActualites(
        ConsulterActualites cas, CancellationToken annulation, int page = 1, int taille = TailleParDefaut) =>
        VersHttp(await cas.ListerAsync(page, taille, annulation));

    private static async Task<Results<Ok<ActualiteDetail>, ProblemHttpResult>> LireActualite(
        string slug, ConsulterActualites cas, CancellationToken annulation) =>
        VersHttp(await cas.DetailAsync(slug, annulation));

    private static async Task<Ok<IReadOnlyList<CampagneDto>>> ListerCampagnes(
        ConsulterCampagnes cas, CancellationToken annulation) =>
        TypedResults.Ok(await cas.ListerActivesAsync(annulation));
}