using Asdm.Application.Abstractions;

using Microsoft.Extensions.Logging;

namespace Asdm.Infrastructure.Courriel;

/// <summary>
/// Implémentation D'ATTENTE de <see cref="IEmailSender"/> : elle n'envoie rien.
/// Le vrai envoi (Brevo) arrive au module 8 avec le formulaire de contact, et remplacera cette classe.
/// </summary>
/// <remarks>
/// Elle existe parce qu'au démarrage, ASP.NET Core vérifie que TOUS les services enregistrés peuvent être créés :
/// sans elle, l'API refuserait de démarrer. Le journal ne contient ni l'adresse, ni le sujet, ni le texte
/// de l'e-mail (données personnelles, RGPD).
/// </remarks>
internal sealed partial class EmailNonEnvoye(ILogger<EmailNonEnvoye> journal) : IEmailSender
{
    public Task EnvoyerAsync(EmailSortant email, CancellationToken annulation)
    {
        Signaler(journal);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "E-mail NON envoyé : l'envoi réel sera branché au module 8.")]
    private static partial void Signaler(ILogger journal);
}