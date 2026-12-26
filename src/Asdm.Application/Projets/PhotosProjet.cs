using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

/// <param name="Contenu">Les octets du fichier envoyé par le bureau.</param>
public sealed record AjouterPhotoCommande(Guid ProjetId, ReadOnlyMemory<byte> Contenu, string? TexteAlternatif);

/// <summary>Cas d'usage admin : téléverser une photo et l'ajouter à un projet.</summary>
/// <remarks>
/// Deux systèmes à garder d'accord : le fichier (dans le stockage) et la ligne en base.
/// Si l'ajout échoue après l'enregistrement du fichier, on supprime le fichier : pas d'image orpheline.
/// </remarks>
public sealed class AjouterPhotoProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail, IStockagePhotos stockage)
{
    public async Task<Resultat<Guid>> ExecuterAsync(AjouterPhotoCommande commande, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(commande.ProjetId, annulation) is not { } projet)
        {
            return Resultat.Echec<Guid>(Erreurs.ProjetIntrouvable);
        }

        Resultat<FormatImage> verification = VerificationImage.Verifier(commande.Contenu.Span);
        if (!verification.EstReussi)
        {
            return Resultat.Echec<Guid>(verification.Erreur!);
        }

        Uri adresse = await stockage.EnregistrerAsync(commande.Contenu, verification.Valeur, annulation);
        try
        {
            Resultat<Photo> ajout = Resultat.Capturer(() => projet.AjouterPhoto(adresse, commande.TexteAlternatif));
            if (ajout.Valeur is not { } photo)
            {
                await stockage.SupprimerAsync(adresse, CancellationToken.None);
                return Resultat.Echec<Guid>(ajout.Erreur!);
            }

            await uniteDeTravail.EnregistrerAsync(annulation);
            return Resultat.Succes(photo.Id);
        }
        catch
        {
            await stockage.SupprimerAsync(adresse, CancellationToken.None); // la base a échoué : le fichier ne sert à rien
            throw;
        }
    }
}

/// <summary>Cas d'usage admin : retirer une photo d'un projet (et supprimer le fichier).</summary>
public sealed class RetirerPhotoProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail, IStockagePhotos stockage)
{
    public async Task<Resultat> ExecuterAsync(Guid projetId, Guid photoId, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(projetId, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        Uri? adresse = projet.Photos.FirstOrDefault(p => p.Id == photoId)?.Url;
        Resultat retrait = Resultat.Capturer(() => projet.RetirerPhoto(photoId));
        if (!retrait.EstReussi)
        {
            return retrait;
        }

        await uniteDeTravail.EnregistrerAsync(annulation);

        // Le fichier n'est supprimé qu'une fois la base à jour : jamais de photo affichée sans son image.
        if (adresse is not null)
        {
            await stockage.SupprimerAsync(adresse, CancellationToken.None);
        }

        return retrait;
    }
}

/// <summary>Cas d'usage admin : changer l'ordre des photos (la première est la photo principale).</summary>
public sealed class DeplacerPhotoProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid projetId, Guid photoId, int position, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(projetId, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        Resultat deplacement = Resultat.Capturer(() => projet.DeplacerPhoto(photoId, position));
        if (deplacement.EstReussi)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return deplacement;
    }
}