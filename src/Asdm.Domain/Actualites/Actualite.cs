using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Actualites;

/// <summary>Une nouvelle de l'association (avancée d'un projet, compte rendu…), datée à sa publication.</summary>
public sealed class Actualite : ContenuPubliable
{
    public const int TitreLongueurMax = 120;
    public const int ContenuLongueurMax = 20_000;

    private Actualite(string titre, string contenu)
    {
        Titre = titre;
        Slug = Slug.DepuisTitre(titre);
        Contenu = contenu;
    }

    public string Titre { get; private set; }

    public Slug Slug { get; private set; }

    public string Contenu { get; private set; }

    public static Actualite Creer(string? titre, string? contenu) =>
        new(
            Garde.TexteObligatoire(titre, "Le titre", TitreLongueurMax),
            Garde.TexteObligatoire(contenu, "Le contenu", ContenuLongueurMax));

    public void Modifier(string? titre, string? contenu)
    {
        Titre = Garde.TexteObligatoire(titre, "Le titre", TitreLongueurMax);
        Contenu = Garde.TexteObligatoire(contenu, "Le contenu", ContenuLongueurMax);

        if (Statut == StatutPublication.Brouillon)
        {
            Slug = Slug.DepuisTitre(Titre);
        }
    }
}