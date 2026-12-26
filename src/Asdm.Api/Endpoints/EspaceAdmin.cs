using Asdm.Api.Authentification;
using Asdm.Application.Actualites;
using Asdm.Application.Campagnes;
using Asdm.Application.Commun;
using Asdm.Application.Contact;
using Asdm.Application.Projets;
using Asdm.Application.TableauDeBord;
using Asdm.Domain.Projets;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using static Asdm.Api.Http.ReponsesHttp;

namespace Asdm.Api.Endpoints;

/// <summary>
/// Les endpoints de l'espace admin : tout ce qui MODIFIE le site.
/// </summary>
/// <remarks>
/// Tout le groupe exige la politique <see cref="Politiques.Bureau"/> (AUTORISATION) :
/// sans jeton → 401 (« qui êtes-vous ? ») ; avec un jeton mais sans le rôle ou sans double authentification
/// → 403 (« je sais qui vous êtes, mais vous n'avez pas le droit »).
/// Les mêmes cas d'usage qu'avant font le travail : l'API ne fait que les exposer.
/// </remarks>
public static class EspaceAdmin
{
    public sealed record ProjetSaisi(string? Titre, string? Resume, string? Description, DomaineProjet Domaine);

    public sealed record NouvellePosition(int Position);

    public sealed record IdentifiantCree(Guid Id);

    public sealed record NombreMessages(int Nombre);

    /// <summary>Un peu plus que la taille maximale d'une photo, pour laisser la place à l'enveloppe du formulaire.</summary>
    private const long TailleMaxRequetePhoto = VerificationImage.TailleMax + (512 * 1024);

    /// <summary>Messages par page dans l'espace admin.</summary>
    public const int TailleMessages = 20;

    public static IEndpointRouteBuilder MapEspaceAdmin(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder admin = app.MapGroup("/api/admin").RequireAuthorization(Politiques.Bureau);

        admin.MapGet("/tableau-de-bord", async (ConsulterTableauDeBord cas, CancellationToken a) => TypedResults.Ok(await cas.ExecuterAsync(a)))
            .WithTags("Admin : tableau de bord")
            .WithSummary("Les chiffres clés et la liste de ce qui est à traiter, pour l'accueil de l'espace admin.");

        RouteGroupBuilder projets = admin.MapGroup("/projets").WithTags("Admin : projets");
        projets.MapGet("", async (ConsulterProjetsAdmin cas, CancellationToken a) => TypedResults.Ok(await cas.ListerAsync(a)));
        projets.MapGet("/{id:guid}", async (Guid id, ConsulterProjetsAdmin cas, CancellationToken a) => VersHttp(await cas.DetailAsync(id, a)));
        projets.MapPost("", CreerProjet);
        projets.MapPut("/{id:guid}", async (Guid id, ProjetSaisi saisie, ModifierProjet cas, CancellationToken a) =>
            VersHttp(await cas.ExecuterAsync(new ModifierProjetCommande(id, saisie.Titre, saisie.Resume, saisie.Description, saisie.Domaine), a)));
        projets.MapDelete("/{id:guid}", async (Guid id, SupprimerProjet cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Supprime un brouillon (un projet publié s'archive).");
        projets.MapPost("/{id:guid}/publication", async (Guid id, PublierProjet cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Met le projet en ligne (ou le remet en ligne après un archivage).");
        projets.MapPost("/{id:guid}/archivage", async (Guid id, ArchiverProjet cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Retire le projet du site sans le supprimer.");

        projets.MapPost("/{id:guid}/photos", AjouterPhoto)
            .DisableAntiforgery() // protection inutile ici : pas de cookie, l'accès se fait par jeton
            .WithMetadata(new RequestSizeLimitAttribute(TailleMaxRequetePhoto))
            .WithSummary("Téléverse une photo (JPEG, PNG ou WebP, 5 Mo maximum) avec sa description.");
        projets.MapDelete("/{id:guid}/photos/{photoId:guid}", async (Guid id, Guid photoId, RetirerPhotoProjet cas, CancellationToken a) =>
            VersHttp(await cas.ExecuterAsync(id, photoId, a)));
        projets.MapPut("/{id:guid}/photos/{photoId:guid}/position", async (Guid id, Guid photoId, NouvellePosition p, DeplacerPhotoProjet cas, CancellationToken a) =>
            VersHttp(await cas.ExecuterAsync(id, photoId, p.Position, a)))
            .WithSummary("Change la place d'une photo (0 = photo principale).");

        RouteGroupBuilder actualites = admin.MapGroup("/actualites").WithTags("Admin : actualités");
        actualites.MapGet("", async (ConsulterActualitesAdmin cas, CancellationToken a) => TypedResults.Ok(await cas.ListerAsync(a)));
        actualites.MapGet("/{id:guid}", async (Guid id, ConsulterActualitesAdmin cas, CancellationToken a) => VersHttp(await cas.DetailAsync(id, a)));
        actualites.MapPost("", CreerActualite);
        actualites.MapPut("/{id:guid}", async (Guid id, EcrireActualiteCommande saisie, ModifierActualite cas, CancellationToken a) =>
            VersHttp(await cas.ExecuterAsync(id, saisie, a)));
        actualites.MapDelete("/{id:guid}", async (Guid id, PublierActualite cas, CancellationToken a) => VersHttp(await cas.SupprimerAsync(id, a)));
        actualites.MapPost("/{id:guid}/publication", async (Guid id, PublierActualite cas, CancellationToken a) => VersHttp(await cas.PublierAsync(id, a)));
        actualites.MapPost("/{id:guid}/archivage", async (Guid id, PublierActualite cas, CancellationToken a) => VersHttp(await cas.ArchiverAsync(id, a)));

        RouteGroupBuilder campagnes = admin.MapGroup("/campagnes").WithTags("Admin : campagnes HelloAsso");
        campagnes.MapGet("", async (ConsulterCampagnesAdmin cas, CancellationToken a) => TypedResults.Ok(await cas.ListerAsync(a)));
        campagnes.MapPost("", CreerCampagne)
            .WithSummary("Enregistre une campagne créée sur HelloAsso : il suffit de coller son lien.");
        campagnes.MapPut("/{id:guid}", async (Guid id, CreerCampagneCommande saisie, ModifierCampagne cas, CancellationToken a) =>
            VersHttp(await cas.ExecuterAsync(id, saisie, a)));
        campagnes.MapPost("/{id:guid}/mise-en-avant", async (Guid id, MettreCampagneEnAvant cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Met la campagne à la une de l'accueil (l'ancienne quitte la une).");
        campagnes.MapPost("/{id:guid}/cloture", async (Guid id, CloturerCampagne cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Clôture la campagne : elle disparaît du site.");

        RouteGroupBuilder messages = admin.MapGroup("/messages").WithTags("Admin : messages de contact");
        messages.MapGet("", async (ConsulterMessages cas, CancellationToken a, int page = 1, int taille = TailleMessages) =>
            VersHttp(await cas.ListerAsync(page, taille, a)))
            .WithSummary("Les messages reçus par le formulaire de contact, les plus récents d'abord.");
        messages.MapGet("/non-lus", async (CompterMessagesNonLus cas, CancellationToken a) => TypedResults.Ok(new NombreMessages(await cas.ExecuterAsync(a))))
            .WithSummary("Le nombre de messages non lus (badge du menu).");
        messages.MapPost("/{id:guid}/lecture", async (Guid id, MarquerMessageLu cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Marque le message comme lu.");
        messages.MapDelete("/{id:guid}", async (Guid id, SupprimerMessage cas, CancellationToken a) => VersHttp(await cas.ExecuterAsync(id, a)))
            .WithSummary("Supprime définitivement le message (par exemple à la demande de son auteur).");

        return app;
    }

    private static async Task<Results<Created<IdentifiantCree>, ProblemHttpResult>> CreerProjet(
        ProjetSaisi saisie, CreerProjet cas, CancellationToken annulation)
    {
        Resultat<Guid> resultat = await cas.ExecuterAsync(
            new CreerProjetCommande(saisie.Titre, saisie.Resume, saisie.Description, saisie.Domaine), annulation);
        return Cree("projets", resultat);
    }

    private static async Task<Results<Created<IdentifiantCree>, ProblemHttpResult>> CreerActualite(
        EcrireActualiteCommande saisie, CreerActualite cas, CancellationToken annulation) =>
        Cree("actualites", await cas.ExecuterAsync(saisie, annulation));

    private static async Task<Results<Created<IdentifiantCree>, ProblemHttpResult>> CreerCampagne(
        CreerCampagneCommande saisie, CreerCampagne cas, CancellationToken annulation) =>
        Cree("campagnes", await cas.ExecuterAsync(saisie, annulation));

    private static async Task<Results<Created<IdentifiantCree>, ProblemHttpResult>> AjouterPhoto(
        Guid id, IFormFile fichier, [FromForm] string? texteAlternatif, AjouterPhotoProjet cas, CancellationToken annulation)
    {
        if (fichier.Length > VerificationImage.TailleMax)
        {
            return Probleme(Erreur.Validation("La photo dépasse 5 Mo. Réduisez-la avant de l'envoyer."));
        }

        using MemoryStream contenu = new();
        await fichier.CopyToAsync(contenu, annulation);

        Resultat<Guid> resultat = await cas.ExecuterAsync(new AjouterPhotoCommande(id, contenu.ToArray(), texteAlternatif), annulation);
        return resultat.EstReussi
            ? TypedResults.Created($"/api/admin/projets/{id}", new IdentifiantCree(resultat.Valeur))
            : Probleme(resultat.Erreur!);
    }

    /// <summary>201 Created : la réponse donne l'identifiant et l'adresse du nouvel élément.</summary>
    private static Results<Created<IdentifiantCree>, ProblemHttpResult> Cree(string collection, Resultat<Guid> resultat) =>
        resultat.EstReussi
            ? TypedResults.Created($"/api/admin/{collection}/{resultat.Valeur}", new IdentifiantCree(resultat.Valeur))
            : Probleme(resultat.Erreur!);
}