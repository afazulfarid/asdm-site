namespace Asdm.Application.Commun;

/// <summary>Une page de résultats : on n'envoie jamais toute la liste d'un coup au navigateur.</summary>
/// <param name="Numero">Numéro de la page, à partir de 1.</param>
/// <param name="Total">Nombre total d'éléments, toutes pages confondues.</param>
public sealed record Page<T>(IReadOnlyList<T> Elements, int Numero, int Taille, int Total)
{
    public int NombreDePages => Total == 0 ? 1 : (int)Math.Ceiling(Total / (double)Taille);

    public bool APageSuivante => Numero < NombreDePages;
}

/// <summary>Contrôle commun des paramètres de pagination reçus de l'extérieur.</summary>
public static class Pagination
{
    public const int TailleMax = 50;

    public static Erreur? Verifier(int numero, int taille)
    {
        if (numero < 1)
        {
            return Erreur.Validation("Le numéro de page commence à 1.");
        }

        return taille is < 1 or > TailleMax
            ? Erreur.Validation($"Une page contient entre 1 et {TailleMax} éléments.")
            : null;
    }
}