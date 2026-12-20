using Asdm.Domain.Commun;

namespace Asdm.Domain.Valeurs;

/// <summary>
/// Objet-valeur : une adresse e-mail dont la forme a été vérifiée.
/// Si un <see cref="Email"/> existe, il est forcément valide : inutile de le revérifier ailleurs.
/// </summary>
/// <remarks>
/// On contrôle seulement la forme générale (un seul @, un domaine avec un point, pas d'espace).
/// La seule vraie preuve qu'une adresse existe, c'est qu'un e-mail y arrive.
/// </remarks>
public sealed record Email
{
    public const int LongueurMax = 254; // limite fixée par la norme des adresses e-mail

    private Email(string valeur) => Valeur = valeur;

    public string Valeur { get; }

    public static Email Creer(string? adresse)
    {
        string texte = Garde.TexteObligatoire(adresse, "L'adresse e-mail", LongueurMax);

        int arobase = texte.IndexOf('@', StringComparison.Ordinal);
        string domaine = arobase > 0 ? texte[(arobase + 1)..] : "";

        bool formeValide =
            arobase > 0
            && arobase == texte.LastIndexOf('@')
            && domaine.Contains('.', StringComparison.Ordinal)
            && !domaine.StartsWith('.')
            && !domaine.EndsWith('.')
            && !texte.Any(char.IsWhiteSpace);

        return formeValide
            ? new Email(texte)
            : throw new DomaineException("Cette adresse e-mail n'est pas valide (exemple : prenom.nom@exemple.fr).");
    }

    public override string ToString() => Valeur;
}