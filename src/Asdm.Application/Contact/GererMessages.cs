using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Contact;

using Microsoft.Extensions.Options;

namespace Asdm.Application.Contact;

/// <summary>Cas d'usage admin : lire les messages reçus.</summary>
public sealed class ConsulterMessages(IMessageContactReader lecture)
{
    public async Task<Resultat<Page<MessageContactDto>>> ListerAsync(int numero, int taille, CancellationToken annulation)
    {
        if (Pagination.Verifier(numero, taille) is { } erreur)
        {
            return Resultat.Echec<Page<MessageContactDto>>(erreur);
        }

        return Resultat.Succes(await lecture.ListerAsync(numero, taille, annulation));
    }
}

/// <summary>Cas d'usage admin : marquer un message comme lu.</summary>
public sealed class MarquerMessageLu(IMessageContactWriter ecriture, IUniteDeTravail uniteDeTravail, TimeProvider horloge)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } message)
        {
            return Resultat.Echec(Erreurs.MessageIntrouvable);
        }

        message.MarquerCommeLu(horloge.GetUtcNow());
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }
}

/// <summary>
/// Cas d'usage admin : supprimer un message tout de suite (demande d'effacement d'un visiteur, spam passé au travers).
/// </summary>
public sealed class SupprimerMessage(IMessageContactWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } message)
        {
            return Resultat.Echec(Erreurs.MessageIntrouvable);
        }

        ecriture.Supprimer(message);
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }
}

/// <summary>
/// Cas d'usage technique (RGPD) : supprimer les messages plus vieux que la durée de conservation.
/// La tâche planifiée de l'API (SuppressionMessagesExpires) l'appelle au démarrage, puis chaque jour.
/// </summary>
public sealed class SupprimerMessagesExpires(
    IMessageContactWriter ecriture,
    IUniteDeTravail uniteDeTravail,
    IOptions<ContactOptions> options,
    TimeProvider horloge)
{
    /// <returns>Le nombre de messages supprimés.</returns>
    public async Task<Resultat<int>> ExecuterAsync(CancellationToken annulation)
    {
        if (options.Value.DureeConservationJours <= 0)
        {
            return Resultat.Echec<int>(Erreur.Validation("La durée de conservation des messages doit être positive."));
        }

        TimeSpan duree = TimeSpan.FromDays(options.Value.DureeConservationJours);
        DateTimeOffset maintenant = horloge.GetUtcNow();

        // La base fait le gros du tri ; la règle exacte reste celle du Domaine (DoitEtreSupprime).
        IReadOnlyList<MessageContact> candidats = await ecriture.ListerRecusAvantAsync(maintenant - duree, annulation);
        int supprimes = 0;
        foreach (MessageContact message in candidats.Where(m => m.DoitEtreSupprime(maintenant, duree)))
        {
            ecriture.Supprimer(message);
            supprimes++;
        }

        if (supprimes > 0)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return Resultat.Succes(supprimes);
    }
}