using Asdm.Application.Commun;
using Asdm.Domain.Contact;

namespace Asdm.Application.Contact;

/// <summary>
/// Réglages du formulaire de contact, lus dans la configuration (section « Contact » d'appsettings.json
/// ou des secrets Azure). Pattern Options : une classe typée plutôt que des chaînes lues partout.
/// </summary>
public sealed class ContactOptions
{
    public const string Section = "Contact";

    /// <summary>Adresse du bureau qui reçoit les messages.</summary>
    public string EmailBureau { get; set; } = "";

    /// <summary>RGPD : durée de conservation des messages, fixée par le bureau (1 an par défaut).</summary>
    public int DureeConservationJours { get; set; } = 365;

    /// <summary>Anti-spam : nombre de messages acceptés depuis une même adresse IP pendant <see cref="FenetreMinutes"/>.</summary>
    public int EnvoisParFenetre { get; set; } = 5;

    /// <summary>Durée de la fenêtre de limitation, en minutes.</summary>
    public int FenetreMinutes { get; set; } = 10;
}

/// <summary>Un message vu dans l'espace admin.</summary>
public sealed record MessageContactDto(
    Guid Id, string Nom, string Email, SujetContact Sujet, string Message, DateTimeOffset RecuLe, bool EstLu);

/// <summary>Lecture des messages pour l'espace admin (implémentée au module 5).</summary>
public interface IMessageContactReader
{
    /// <summary>Les messages, les plus récents d'abord.</summary>
    Task<Page<MessageContactDto>> ListerAsync(int numero, int taille, CancellationToken annulation);

    /// <summary>Le nombre de messages pas encore lus par le bureau.</summary>
    Task<int> CompterNonLusAsync(CancellationToken annulation);
}

/// <summary>Écriture des messages de contact.</summary>
public interface IMessageContactWriter
{
    Task<MessageContact?> TrouverAsync(Guid id, CancellationToken annulation);

    /// <summary>Les messages reçus avant cette date (candidats à la suppression RGPD).</summary>
    Task<IReadOnlyList<MessageContact>> ListerRecusAvantAsync(DateTimeOffset limite, CancellationToken annulation);

    void Ajouter(MessageContact message);

    void Supprimer(MessageContact message);
}