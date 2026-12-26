using Asdm.Application.Commun;

namespace Asdm.Application.Actualites;

/// <summary>Une actualité dans la liste publique : le début du texte suffit.</summary>
public sealed record ActualiteResume(Guid Id, string Slug, string Titre, string Extrait, DateTimeOffset? PublieLe);

/// <summary>Une actualité complète.</summary>
public sealed record ActualiteDetail(Guid Id, string Slug, string Titre, string Contenu, DateTimeOffset? PublieLe);

/// <summary>Lecture publique des actualités (l'écriture viendra avec l'espace admin, module 7).</summary>
public interface IActualiteReader
{
    /// <summary>Les actualités publiées, de la plus récente à la plus ancienne.</summary>
    Task<Page<ActualiteResume>> ListerPublieesAsync(int numero, int taille, CancellationToken annulation);

    Task<ActualiteDetail?> TrouverPublieeParSlugAsync(string slug, CancellationToken annulation);
}

/// <summary>Fabrique le court extrait affiché dans la liste des actualités.</summary>
public static class Extrait
{
    public const int LongueurMax = 220;

    /// <summary>
    /// Le début du texte, coupé à la fin d'un mot et suivi de « … » s'il est trop long.
    /// Les retours à la ligne deviennent des espaces : l'extrait tient en un paragraphe.
    /// </summary>
    public static string Depuis(string texte)
    {
        string uneLigne = string.Join(' ', texte.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (uneLigne.Length <= LongueurMax)
        {
            return uneLigne;
        }

        int coupure = uneLigne.LastIndexOf(' ', LongueurMax);
        return string.Concat(uneLigne.AsSpan(0, coupure > 0 ? coupure : LongueurMax).TrimEnd(",;:.".AsSpan()), "…");
    }
}