using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Contact;

/// <summary>
/// Un message envoyé par le formulaire de contact.
/// RGPD : on garde le strict nécessaire (nom, e-mail, message) et pas plus longtemps que la durée fixée par le bureau.
/// </summary>
public sealed class MessageContact : Entite
{
    public const int NomLongueurMax = 100;
    public const int MessageLongueurMin = 10;
    public const int MessageLongueurMax = 4_000;

    private MessageContact(string nom, Email email, SujetContact sujet, string message, DateTimeOffset recuLe)
    {
        Nom = nom;
        Email = email;
        Sujet = sujet;
        Message = message;
        RecuLe = recuLe;
    }

    public string Nom { get; }

    public Email Email { get; }

    public SujetContact Sujet { get; }

    public string Message { get; }

    public DateTimeOffset RecuLe { get; }

    public DateTimeOffset? LuLe { get; private set; }

    public bool EstLu => LuLe is not null;

    /// <summary>Le message d'un visiteur ne se modifie pas : il n'y a que <see cref="Recevoir"/>, pas de Modifier.</summary>
    public static MessageContact Recevoir(
        string? nom, string? email, SujetContact sujet, string? message, DateTimeOffset maintenant)
    {
        if (!Enum.IsDefined(sujet))
        {
            throw new DomaineException("Le sujet du message n'est pas valide.");
        }

        string texte = Garde.TexteObligatoire(message, "Le message", MessageLongueurMax);
        if (texte.Length < MessageLongueurMin)
        {
            throw new DomaineException($"Le message doit faire au moins {MessageLongueurMin} caractères.");
        }

        return new MessageContact(
            Garde.TexteObligatoire(nom, "Le nom", NomLongueurMax),
            Email.Creer(email),
            sujet,
            texte,
            maintenant);
    }

    public void MarquerCommeLu(DateTimeOffset maintenant) => LuLe ??= maintenant;

    /// <summary>
    /// Règle RGPD : vrai quand le message a dépassé la durée de conservation.
    /// Une tâche planifiée supprimera ces messages chaque jour (module 8).
    /// </summary>
    public bool DoitEtreSupprime(DateTimeOffset maintenant, TimeSpan dureeConservation)
    {
        if (dureeConservation <= TimeSpan.Zero)
        {
            throw new DomaineException("La durée de conservation doit être positive.");
        }

        return RecuLe + dureeConservation <= maintenant;
    }
}