namespace Asdm.Client.Models;

// Modèles d'affichage du module 2.
// Au module 7, ils seront remplacés par les DTO renvoyés par l'API.

/// <summary>Une mission de l'association, telle que définie dans les statuts.</summary>
public sealed record Mission(IconeMission Icone, string Titre, string Description);

public enum IconeMission { Projet, Cooperation, Membres, Accompagnement, Coeur, Plus }

/// <summary>Une étape de la démarche suivie pour chaque projet.</summary>
public sealed record EtapeProjet(string Titre, string Description);

public enum TypeCampagne { Don, EvenementCulturel, CagnotteProjet }

/// <summary>Une campagne HelloAsso affichée sur le site (don, événement, cagnotte).</summary>
public sealed record Campagne(
    TypeCampagne Type,
    string Nom,
    string Description,
    decimal MontantCollecte,
    decimal? Objectif,
    int Participants,
    string Url,
    bool MiseEnAvant = false)
{
    public string LibelleType => Type switch
    {
        TypeCampagne.Don => "Don",
        TypeCampagne.EvenementCulturel => "Événement culturel",
        _ => "Cagnotte projet",
    };

    public string LibelleParticipants => Type == TypeCampagne.EvenementCulturel ? "participants" : "donateurs";

    public string LibelleBouton => Type == TypeCampagne.EvenementCulturel
        ? "Réserver sur HelloAsso"
        : "Faire un don sur HelloAsso";

    /// <summary>Progression vers l'objectif, entre 0 et 100 (null s'il n'y a pas d'objectif).</summary>
    public int? Pourcentage => Objectif is > 0
        ? (int)Math.Min(100, Math.Round(MontantCollecte / Objectif.Value * 100))
        : null;
}

/// <summary>Un événement culturel ouvert à tous.</summary>
public sealed record Evenement(
    string Titre,
    DateTime Date,
    string Lieu,
    string Prix,
    string Description,
    string UrlInscription);
