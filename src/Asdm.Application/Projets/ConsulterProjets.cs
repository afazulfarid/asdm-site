using Asdm.Application.Commun;

namespace Asdm.Application.Projets;

/// <summary>Cas d'usage public : parcourir les projets publiés et ouvrir une fiche.</summary>
public sealed class ConsulterProjets(IProjetReader lecture)
{
    public async Task<Resultat<Page<ProjetResume>>> ListerAsync(int numero, int taille, CancellationToken annulation)
    {
        if (Pagination.Verifier(numero, taille) is { } erreur)
        {
            return Resultat.Echec<Page<ProjetResume>>(erreur);
        }

        return Resultat.Succes(await lecture.ListerPubliesAsync(numero, taille, annulation));
    }

    public async Task<Resultat<ProjetDetail>> DetailAsync(string slug, CancellationToken annulation)
    {
        ProjetDetail? projet = await lecture.TrouverPublieParSlugAsync(slug, annulation);

        // Un brouillon renvoie aussi « introuvable » : on ne révèle pas qu'il existe.
        return projet is null
            ? Resultat.Echec<ProjetDetail>(Erreurs.ProjetIntrouvable)
            : Resultat.Succes(projet);
    }
}