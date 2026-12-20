using System.Globalization;
using System.Text;

using Asdm.Domain.Commun;

namespace Asdm.Domain.Valeurs;

/// <summary>
/// Objet-valeur : la partie lisible d'une adresse de page, tirée du titre.
/// « Puits d'eau à Fomboni » devient « puits-d-eau-a-fomboni » (www.asdm-monimoimdji.fr/projets/puits-d-eau-a-fomboni).
/// Une adresse lisible aide les visiteurs et le référencement Google.
/// </summary>
public sealed record Slug
{
    public const int LongueurMax = 80;

    private Slug(string valeur) => Valeur = valeur;

    public string Valeur { get; }

    public static Slug DepuisTitre(string titre)
    {
        // Les ligatures ne se décomposent pas toutes seules : on les traite à part.
        string texte = titre
            .Replace("œ", "oe", StringComparison.Ordinal)
            .Replace("Œ", "oe", StringComparison.Ordinal)
            .Replace("æ", "ae", StringComparison.Ordinal)
            .Replace("Æ", "ae", StringComparison.Ordinal)
            // FormD sépare chaque lettre de son accent : « é » devient « e » + « ́ ».
            .Normalize(NormalizationForm.FormD);

        StringBuilder slug = new(texte.Length);
        foreach (char c in texte)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue; // c'est un accent : on le retire
            }

            if (char.IsAsciiLetterOrDigit(c))
            {
                slug.Append(char.ToLowerInvariant(c));
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-'); // espaces, apostrophes, ponctuation : un seul tiret
            }
        }

        string valeur = slug.ToString().TrimEnd('-');
        if (valeur.Length > LongueurMax)
        {
            valeur = valeur[..LongueurMax].TrimEnd('-');
        }

        return valeur.Length > 0
            ? new Slug(valeur)
            : throw new DomaineException("Le titre doit contenir au moins une lettre ou un chiffre.");
    }

    public override string ToString() => Valeur;
}