using Asdm.Application.Abstractions;
using Asdm.Application.Commun;

namespace Asdm.Application.Projets;

/// <summary>Cas d'usage admin : rendre un projet visible sur le site.</summary>
/// <param name="horloge">
/// <see cref="TimeProvider"/> fournit l'heure : en production l'horloge réelle,
/// dans les tests une horloge réglée à la date voulue.
/// </param>
public sealed class PublierProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail, TimeProvider horloge)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        Resultat publication = Resultat.Capturer(() => projet.Publier(horloge.GetUtcNow()));
        if (publication.EstReussi)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return publication;
    }
}

/// <summary>Cas d'usage admin : retirer un projet du site sans le supprimer.</summary>
public sealed class ArchiverProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        Resultat archivage = Resultat.Capturer(projet.Archiver);
        if (archivage.EstReussi)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return archivage;
    }
}