using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Projets;

/// <summary>
/// Un projet de l'association à Fomboni, avec ses photos.
/// </summary>
/// <remarks>
/// Encapsulation : toutes les propriétés ont un <c>private set</c>. On ne peut changer un projet
/// qu'avec ses méthodes (<see cref="Modifier"/>, <see cref="AjouterPhoto"/>…), qui vérifient les règles.
/// Il est donc impossible d'obtenir un projet sans titre ou avec 50 photos.
/// </remarks>
public sealed class Projet : ContenuPubliable
{
    public const int TitreLongueurMax = 120;
    public const int ResumeLongueurMax = 300;
    public const int DescriptionLongueurMax = 20_000;
    public const int PhotosMax = 20;

    private readonly List<Photo> _photos = [];

    private Projet(string titre, string resume, string description, DomaineProjet domaine)
    {
        Titre = titre;
        Slug = Slug.DepuisTitre(titre);
        Resume = resume;
        Description = description;
        Domaine = domaine;
    }

    public string Titre { get; private set; }

    public Slug Slug { get; private set; }

    /// <summary>Quelques lignes affichées dans la liste des projets.</summary>
    public string Resume { get; private set; }

    public string Description { get; private set; }

    public DomaineProjet Domaine { get; private set; }

    /// <summary>Dans l'ordre d'affichage. En lecture seule : on passe par les méthodes du projet.</summary>
    public IReadOnlyList<Photo> Photos => _photos.AsReadOnly();

    /// <summary>Une « fabrique » plutôt qu'un constructeur public : le nom dit ce qu'on fait, et on valide avant de créer.</summary>
    public static Projet Creer(string? titre, string? resume, string? description, DomaineProjet domaine)
    {
        (string t, string r, string d) = Valider(titre, resume, description, domaine);
        return new Projet(t, r, d, domaine);
    }

    public void Modifier(string? titre, string? resume, string? description, DomaineProjet domaine)
    {
        (Titre, Resume, Description) = Valider(titre, resume, description, domaine);
        Domaine = domaine;

        // Une fois publié, l'adresse ne change plus : les liens partagés sur les réseaux restent valides.
        if (Statut == StatutPublication.Brouillon)
        {
            Slug = Slug.DepuisTitre(Titre);
        }
    }

    public Photo AjouterPhoto(Uri url, string? texteAlternatif)
    {
        if (_photos.Count >= PhotosMax)
        {
            throw new DomaineException($"Un projet ne peut pas avoir plus de {PhotosMax} photos.");
        }

        Photo photo = new(url, texteAlternatif);
        _photos.Add(photo);
        return photo;
    }

    public void RetirerPhoto(Guid photoId)
    {
        Photo photo = TrouverPhoto(photoId);

        if (EstVisibleDuPublic && _photos.Count == 1)
        {
            throw new DomaineException("Un projet publié doit garder au moins une photo.");
        }

        _photos.Remove(photo);
    }

    /// <param name="position">Nouvelle place de la photo, à partir de 0 (0 = photo principale).</param>
    public void DeplacerPhoto(Guid photoId, int position)
    {
        Photo photo = TrouverPhoto(photoId);

        if (position < 0 || position >= _photos.Count)
        {
            throw new DomaineException($"La position doit être comprise entre 0 et {_photos.Count - 1}.");
        }

        _photos.Remove(photo);
        _photos.Insert(position, photo);
    }

    /// <summary>Règle propre aux projets : la fiche publique montre toujours au moins une photo.</summary>
    protected override void VerifierAvantPublication()
    {
        if (_photos.Count == 0)
        {
            throw new DomaineException("Ajoutez au moins une photo avant de publier le projet.");
        }
    }

    private static (string Titre, string Resume, string Description) Valider(
        string? titre, string? resume, string? description, DomaineProjet domaine)
    {
        if (!Enum.IsDefined(domaine))
        {
            throw new DomaineException("Le domaine du projet n'est pas valide.");
        }

        return (
            Garde.TexteObligatoire(titre, "Le titre", TitreLongueurMax),
            Garde.TexteObligatoire(resume, "Le résumé", ResumeLongueurMax),
            Garde.TexteObligatoire(description, "La description", DescriptionLongueurMax));
    }

    private Photo TrouverPhoto(Guid photoId) =>
        _photos.Find(p => p.Id == photoId)
        ?? throw new DomaineException("Cette photo n'appartient pas au projet.");
}