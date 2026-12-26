using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Contact;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Asdm.Application.Contact;

/// <summary>Ce que le visiteur saisit dans le formulaire de contact.</summary>
public sealed record EnvoyerMessageCommande(string? Nom, string? Email, SujetContact Sujet, string? Message);

/// <summary>
/// Cas d'usage public : un visiteur envoie un message. Il est enregistré, puis le bureau est prévenu par e-mail.
/// </summary>
/// <remarks>
/// Responsabilité unique (le S de SOLID) : cette classe orchestre (valider, enregistrer, prévenir).
/// Elle ne sait ni écrire en base ni envoyer un e-mail : d'autres classes s'en chargent, derrière des interfaces.
/// </remarks>
public sealed partial class EnvoyerMessageContact(
    IMessageContactWriter ecriture,
    IUniteDeTravail uniteDeTravail,
    IEmailSender emails,
    IOptions<ContactOptions> options,
    TimeProvider horloge,
    ILogger<EnvoyerMessageContact> journal)
{
    public async Task<Resultat> ExecuterAsync(EnvoyerMessageCommande commande, CancellationToken annulation)
    {
        Resultat<MessageContact> reception = Resultat.Capturer(() => MessageContact.Recevoir(
            commande.Nom, commande.Email, commande.Sujet, commande.Message, horloge.GetUtcNow()));

        if (reception.Valeur is not { } message)
        {
            return Resultat.Echec(reception.Erreur!);
        }

        // 1. On enregistre D'ABORD : si l'e-mail échoue, le message n'est pas perdu (il est dans l'espace admin).
        ecriture.Ajouter(message);
        await uniteDeTravail.EnregistrerAsync(annulation);

        // 2. Puis on prévient le bureau.
        try
        {
            await emails.EnvoyerAsync(CreerEmailBureau(message), annulation);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Pour le visiteur, c'est un succès : son message est bien reçu. On garde la trace pour le bureau.
            JournaliserEchecEmail(message.Id, e);
        }

        return Resultat.Succes();
    }

    private EmailSortant CreerEmailBureau(MessageContact message) => new(
        Destinataire: options.Value.EmailBureau,
        Sujet: $"[Site ASDM] Nouveau message : {message.Sujet}",
        Corps: $"""
            Nouveau message reçu depuis le formulaire de contact du site.

            De : {message.Nom} <{message.Email}>
            Sujet : {message.Sujet}
            Reçu le : {message.RecuLe:dd/MM/yyyy HH:mm} (UTC)

            {message.Message}

            Pour répondre, utilisez simplement « Répondre » dans votre messagerie.
            """,
        RepondreA: message.Email.Valeur);

    // RGPD : le journal ne contient que l'identifiant du message, jamais le nom, l'e-mail ou le texte.
    // [LoggerMessage] génère un code de journalisation rapide à la compilation.
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Message de contact {MessageId} enregistré, mais l'e-mail au bureau n'a pas pu être envoyé.")]
    private partial void JournaliserEchecEmail(Guid messageId, Exception erreur);
}