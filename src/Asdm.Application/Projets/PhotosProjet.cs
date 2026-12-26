using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

/// <param name="Url">Adresse de la photo déjà envoyée au service d'images (le téléversement arrive au module 7).</param>
public sealed record AjouterPhotoCommande(Guid ProjetId, Uri Url, string? TexteAlternatif);

/// <summary>Cas d'usage admin : ajouter une photo à un projet.</summary>
public sealed class AjouterPhotoProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(AjouterPhotoCommande commande, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(commande.ProjetId, annulation) is not { } projet)
        {
            return Resultat.Echec<Guid>(Erreurs.ProjetIntrouvable);
        }

        Resultat<Photo> ajout = Resultat.Capturer(() => projet.AjouterPhoto(commande.Url, commande.TexteAlternatif));
        if (ajout.Valeur is not { } photo)
        {
            return Resultat.Echec<Guid>(ajout.Erreur!);
        }

        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes(photo.Id);
    }
}

/// <summary>Cas d'usage admin : retirer une photo d'un projet.</summary>
public sealed class RetirerPhotoProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid projetId, Guid photoId, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(projetId, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        Resultat retrait = Resultat.Capturer(() => projet.RetirerPhoto(photoId));
        if (retrait.EstReussi)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return retrait;
    }
}