namespace Asdm.Application.Abstractions;

/// <summary>Un e-mail à envoyer, en texte simple.</summary>
/// <param name="RepondreA">Adresse utilisée quand le bureau clique sur « Répondre » (celle du visiteur).</param>
public sealed record EmailSortant(string Destinataire, string Sujet, string Corps, string? RepondreA = null);

/// <summary>
/// Envoie un e-mail. Inversion des dépendances (le D de SOLID) : l'Application définit ce dont elle a besoin,
/// l'Infrastructure l'implémente (Brevo au module 8), et les tests utilisent une doublure.
/// Changer de fournisseur d'e-mails ne touchera jamais au code de cette couche.
/// </summary>
public interface IEmailSender
{
    Task EnvoyerAsync(EmailSortant email, CancellationToken annulation);
}