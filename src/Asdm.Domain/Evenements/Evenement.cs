using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Evenements;

/// <summary>
/// Un événement culturel ouvert à tous. Les événements privés réservés aux membres
/// restent sur HelloAsso et ne sont jamais publiés sur le site.
/// </summary>
public sealed class Evenement : ContenuPubliable
{
    public const int TitreLongueurMax = 120;
    public const int LieuLongueurMax = 200;
    public const int TarifLongueurMax = 100;
    public const int DescriptionLongueurMax = 5_000;

    private Evenement(Donnees donnees) => Appliquer(donnees);

    // Réservé à EF Core, qui relit les valeurs en base puis les replace une à une.
    // Privé : impossible de créer un événement sans passer par Creer et ses règles.
    private Evenement()
    {
    }

    public string Titre { get; private set; } = "";

    public DateTimeOffset Debut { get; private set; }

    /// <summary>Facultative : sans fin indiquée, l'événement se termine le jour même.</summary>
    public DateTimeOffset? Fin { get; private set; }

    public string Lieu { get; private set; } = "";

    /// <summary>Texte libre affiché dans la liste : « Gratuit », « 10 € / 5 € enfants »…</summary>
    public string Tarif { get; private set; } = "";

    public string Description { get; private set; } = "";

    /// <summary>Billetterie HelloAsso. Facultative pour un événement gratuit sans inscription.</summary>
    public LienHelloAsso? LienInscription { get; private set; }

    public bool EstAnnule { get; private set; }

    public static Evenement Creer(
        string? titre,
        DateTimeOffset debut,
        DateTimeOffset? fin,
        string? lieu,
        string? tarif,
        string? description,
        string? lienInscription) =>
        new(Valider(titre, debut, fin, lieu, tarif, description, lienInscription));

    public void Modifier(
        string? titre,
        DateTimeOffset debut,
        DateTimeOffset? fin,
        string? lieu,
        string? tarif,
        string? description,
        string? lienInscription) =>
        Appliquer(Valider(titre, debut, fin, lieu, tarif, description, lienInscription));

    /// <summary>On annule plutôt que de supprimer : les inscrits doivent voir que l'événement n'a pas lieu.</summary>
    public void Annuler() => EstAnnule = true;

    /// <summary>Un événement est passé quand sa fin (ou, à défaut, la fin de son jour de début) est dépassée.</summary>
    public bool EstPasse(DateTimeOffset maintenant)
    {
        DateTimeOffset fin = Fin ?? new DateTimeOffset(Debut.Date.AddDays(1), Debut.Offset);
        return fin <= maintenant;
    }

    private static Donnees Valider(
        string? titre,
        DateTimeOffset debut,
        DateTimeOffset? fin,
        string? lieu,
        string? tarif,
        string? description,
        string? lienInscription)
    {
        if (fin is not null && fin <= debut)
        {
            throw new DomaineException("La fin de l'événement doit être après son début.");
        }

        return new Donnees(
            Garde.TexteObligatoire(titre, "Le titre", TitreLongueurMax),
            debut,
            fin,
            Garde.TexteObligatoire(lieu, "Le lieu", LieuLongueurMax),
            Garde.TexteObligatoire(tarif, "Le tarif", TarifLongueurMax),
            Garde.TexteObligatoire(description, "La description", DescriptionLongueurMax),
            string.IsNullOrWhiteSpace(lienInscription) ? null : LienHelloAsso.Creer(lienInscription));
    }

    private void Appliquer(Donnees v)
    {
        (Titre, Debut, Fin, Lieu, Tarif, Description, LienInscription) =
            (v.Titre, v.Debut, v.Fin, v.Lieu, v.Tarif, v.Description, v.LienInscription);
    }

    /// <summary>Toutes les valeurs déjà validées : on valide tout AVANT de modifier quoi que ce soit.</summary>
    private sealed record Donnees(
        string Titre,
        DateTimeOffset Debut,
        DateTimeOffset? Fin,
        string Lieu,
        string Tarif,
        string Description,
        LienHelloAsso? LienInscription);
}