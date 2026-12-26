using Asdm.Application.Abstractions;

using Microsoft.Extensions.Logging;

namespace Asdm.Infrastructure.Courriel;

/// <summary>
/// Implémentation de <see cref="IEmailSender"/> qui N'ENVOIE RIEN : elle sert en local tant que Brevo
/// n'est pas configuré (pas de clé d'API dans les secrets).
/// </summary>
/// <remarks>
/// Le formulaire de contact marche quand même : le message est enregistré et apparaît dans l'espace admin.
/// En production, l'API refuse de démarrer sans Brevo (voir Program.cs) : on ne perd pas d'e-mails sans le savoir.
/// Le journal ne contient ni l'adresse, ni le sujet, ni le texte de l'e-mail (données personnelles, RGPD).
/// </remarks>
internal sealed partial class EmailNonEnvoye(ILogger<EmailNonEnvoye> journal) : IEmailSender
{
    public Task EnvoyerAsync(EmailSortant email, CancellationToken annulation)
    {
        Signaler(journal);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "E-mail NON envoyé : Brevo n'est pas configuré (secrets « Brevo:CleApi » et « Brevo:EmailExpediteur »).")]
    private static partial void Signaler(ILogger journal);
}