using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Campagnes;

/// <summary>
/// Une campagne HelloAsso publique (don, cagnotte d'un projet, événement culturel).
/// Le bureau la crée sur HelloAsso puis colle son lien dans l'espace admin.
/// Le paiement se fait à 100 % chez HelloAsso : le site ne voit jamais d'argent ni de carte bancaire.
/// </summary>
public sealed class Campagne : Entite
{
    public const int NomLongueurMax = 120;
    public const int DescriptionLongueurMax = 1_000;

    private Campagne(TypeCampagne type, string nom, string description, LienHelloAsso lien, Montant? objectif)
    {
        Type = type;
        Nom = nom;
        Description = description;
        Lien = lien;
        Objectif = objectif;
    }

    public TypeCampagne Type { get; private set; }

    public string Nom { get; private set; }

    public string Description { get; private set; }

    public LienHelloAsso Lien { get; private set; }

    /// <summary>Facultatif : une campagne de dons permanente n'a pas forcément d'objectif.</summary>
    public Montant? Objectif { get; private set; }

    /// <summary>Affichée en grand sur la page d'accueil.</summary>
    public bool EstMiseEnAvant { get; private set; }

    /// <summary>Une campagne clôturée n'est plus affichée sur le site.</summary>
    public bool EstCloturee { get; private set; }

    public CompteurCampagne Compteur { get; private set; } = CompteurCampagne.Vide;

    /// <summary>Progression vers l'objectif, de 0 à 100 ; <c>null</c> s'il n'y a pas d'objectif.</summary>
    public int? Pourcentage =>
        Objectif is { Euros: > 0 } objectif
            ? (int)Math.Min(100, Math.Round(Compteur.MontantCollecte.Euros / objectif.Euros * 100))
            : null;

    public static Campagne Creer(
        TypeCampagne type, string? nom, string? description, string? lien, decimal? objectifEnEuros)
    {
        (string n, string d, LienHelloAsso l, Montant? o) = Valider(type, nom, description, lien, objectifEnEuros);
        return new Campagne(type, n, d, l, o);
    }

    public void Modifier(TypeCampagne type, string? nom, string? description, string? lien, decimal? objectifEnEuros)
    {
        (Nom, Description, Lien, Objectif) = Valider(type, nom, description, lien, objectifEnEuros);
        Type = type;
    }

    /// <remarks>
    /// « Une seule campagne mise en avant à la fois » concerne plusieurs campagnes :
    /// ce sera vérifié dans la couche Application (module 4), qui les voit toutes.
    /// </remarks>
    public void MettreEnAvant()
    {
        if (EstCloturee)
        {
            throw new DomaineException("Une campagne clôturée ne peut pas être mise en avant.");
        }

        EstMiseEnAvant = true;
    }

    public void RetirerDeLaUne() => EstMiseEnAvant = false;

    public void Cloturer()
    {
        EstCloturee = true;
        EstMiseEnAvant = false;
    }

    /// <summary>
    /// Enregistre les chiffres reçus de HelloAsso (module 9).
    /// Les notifications HelloAsso peuvent arriver dans le désordre : des chiffres plus anciens
    /// que ceux déjà connus sont ignorés, pour que le compteur ne recule jamais à tort.
    /// </summary>
    /// <returns><c>true</c> si le compteur a changé.</returns>
    public bool MettreAJourCompteur(Montant montantCollecte, int participants, DateTimeOffset le)
    {
        if (participants < 0)
        {
            throw new DomaineException("Le nombre de participants ne peut pas être négatif.");
        }

        if (Compteur.MisAJourLe is { } dernier && le <= dernier)
        {
            return false;
        }

        Compteur = new CompteurCampagne(montantCollecte, participants, le);
        return true;
    }

    private static (string Nom, string Description, LienHelloAsso Lien, Montant? Objectif) Valider(
        TypeCampagne type, string? nom, string? description, string? lien, decimal? objectifEnEuros)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomaineException("Le type de campagne n'est pas valide.");
        }

        Montant? objectif = objectifEnEuros is null ? null : Montant.EnEuros(objectifEnEuros.Value);
        if (objectif is { Euros: 0 })
        {
            throw new DomaineException("L'objectif doit être supérieur à 0 € (ou laissez-le vide).");
        }

        return (
            Garde.TexteObligatoire(nom, "Le nom", NomLongueurMax),
            Garde.TexteObligatoire(description, "La description", DescriptionLongueurMax),
            LienHelloAsso.Creer(lien),
            objectif);
    }
}