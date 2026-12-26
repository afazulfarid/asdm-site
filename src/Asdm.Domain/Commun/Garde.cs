namespace Asdm.Domain.Commun;

/// <summary>
/// Contrôles réutilisés par toutes les entités : on écrit chaque règle une seule fois.
/// <c>internal</c> : c'est un outil du Domaine, pas une partie de son contrat public.
/// </summary>
internal static class Garde
{
    /// <summary>Retire les espaces autour du texte et vérifie qu'il est rempli et pas trop long.</summary>
    /// <param name="nomChamp">Nom du champ avec son article, par exemple « Le titre ».</param>
    public static string TexteObligatoire(string? valeur, string nomChamp, int longueurMax)
    {
        string texte = valeur?.Trim() ?? "";
        if (texte.Length == 0)
        {
            throw new DomaineException($"{nomChamp} est obligatoire.");
        }

        return LongueurMax(texte, nomChamp, longueurMax);
    }

    /// <summary>Comme <see cref="TexteObligatoire"/>, mais un texte vide devient <c>null</c>.</summary>
    public static string? TexteFacultatif(string? valeur, string nomChamp, int longueurMax)
    {
        string texte = valeur?.Trim() ?? "";
        return texte.Length == 0 ? null : LongueurMax(texte, nomChamp, longueurMax);
    }

    /// <summary>Vérifie qu'une adresse web est absolue et en https (pas de contenu « mixte » non chiffré).</summary>
    public static Uri UrlHttps(Uri? url, string nomChamp)
    {
        if (url is null)
        {
            throw new DomaineException($"{nomChamp} est obligatoire.");
        }

        if (!url.IsAbsoluteUri || url.Scheme != Uri.UriSchemeHttps)
        {
            throw new DomaineException($"{nomChamp} doit être une adresse complète commençant par https://.");
        }

        return url;
    }

    private static string LongueurMax(string texte, string nomChamp, int longueurMax) =>
        texte.Length <= longueurMax
            ? texte
            : throw new DomaineException($"{nomChamp} ne doit pas dépasser {longueurMax} caractères.");
}