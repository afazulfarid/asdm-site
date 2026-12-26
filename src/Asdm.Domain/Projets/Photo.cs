using Asdm.Domain.Commun;

namespace Asdm.Domain.Projets;

/// <summary>
/// Une photo d'un projet. Elle n'existe qu'à l'intérieur de son <see cref="Projet"/> :
/// on l'ajoute ou on la retire toujours en passant par le projet.
/// </summary>
public sealed class Photo : Entite
{
    public const int TexteAlternatifLongueurMax = 250;

    // internal : seul le Domaine (donc Projet) peut créer une photo.
    internal Photo(Uri url, string? texteAlternatif)
    {
        Url = Garde.UrlHttps(url, "L'adresse de la photo");
        // Accessibilité (WCAG) : une personne aveugle entend ce texte à la place de l'image.
        TexteAlternatif = Garde.TexteObligatoire(
            texteAlternatif, "La description de la photo", TexteAlternatifLongueurMax);
    }

    public Uri Url { get; }

    public string TexteAlternatif { get; }
}