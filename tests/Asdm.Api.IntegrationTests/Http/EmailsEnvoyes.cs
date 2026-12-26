using System.Collections.Concurrent;

using Asdm.Application.Abstractions;

namespace Asdm.Api.IntegrationTests.Http;

/// <summary>
/// Doublure de <see cref="IEmailSender"/> pour les tests : elle garde les e-mails au lieu de les envoyer.
/// </summary>
/// <remarks>
/// Substitution de Liskov : l'API l'utilise exactement comme Brevo, sans le savoir.
/// Elle protège aussi votre boîte mail : même si une vraie clé Brevo est dans vos secrets locaux,
/// les tests n'envoient jamais rien.
/// </remarks>
public sealed class EmailsEnvoyes : IEmailSender
{
    private readonly ConcurrentQueue<EmailSortant> _emails = new();

    public IReadOnlyCollection<EmailSortant> Tous => _emails;

    public Task EnvoyerAsync(EmailSortant email, CancellationToken annulation)
    {
        _emails.Enqueue(email);
        return Task.CompletedTask;
    }
}