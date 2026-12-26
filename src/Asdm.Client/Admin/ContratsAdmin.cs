using Asdm.Client.Models;

namespace Asdm.Client.Admin;

// Les formats échangés avec « /api/auth » et « /api/admin » (mêmes noms que côté API).

public sealed record ProfilApi(string Email, IReadOnlyList<string> Roles, bool DoubleAuthentificationActive, bool SessionVerifiee);

public sealed record ConfigurationDoubleAuthentificationApi(bool Active, string? Cle, string? AdresseApplication);

public sealed record CodesDeSecoursApi(IReadOnlyList<string> Codes);

public sealed record IdentifiantApi(Guid Id);

public enum StatutPublication { Brouillon, Publie, Archive }

public sealed record ProjetAdminResumeApi(
    Guid Id, string Slug, string Titre, DomaineProjet Domaine, StatutPublication Statut, DateTimeOffset? PublieLe, int NombrePhotos);

public sealed record PhotoAdminApi(Guid Id, Uri Url, string TexteAlternatif);

public sealed record ProjetAdminApi(
    Guid Id, string Slug, string Titre, string Resume, string Description, DomaineProjet Domaine,
    StatutPublication Statut, DateTimeOffset? PublieLe, IReadOnlyList<PhotoAdminApi> Photos);

public sealed record ActualiteAdminResumeApi(Guid Id, string Slug, string Titre, StatutPublication Statut, DateTimeOffset? PublieLe);

public sealed record ActualiteAdminApi(Guid Id, string Slug, string Titre, string Contenu, StatutPublication Statut, DateTimeOffset? PublieLe);

public sealed record CampagneAdminApi(
    Guid Id, TypeCampagne Type, string Nom, string Description, Uri Lien, decimal? Objectif, decimal MontantCollecte,
    int Participants, DateTimeOffset? CompteurMisAJourLe, bool EstMiseEnAvant, bool EstCloturee);

/// <summary>Les champs d'un projet tels que saisis dans le formulaire.</summary>
public sealed class ProjetSaisi
{
    public string Titre { get; set; } = "";

    public string Resume { get; set; } = "";

    public string Description { get; set; } = "";

    public DomaineProjet Domaine { get; set; } = DomaineProjet.Education;
}

public sealed class ActualiteSaisie
{
    public string Titre { get; set; } = "";

    public string Contenu { get; set; } = "";
}

public sealed class CampagneSaisie
{
    public TypeCampagne Type { get; set; } = TypeCampagne.Don;

    public string Nom { get; set; } = "";

    public string Description { get; set; } = "";

    public string Lien { get; set; } = "";

    public decimal? ObjectifEnEuros { get; set; }
}

/// <summary>La réponse d'une action admin : réussie, ou refusée avec un message à afficher.</summary>
public sealed record Reponse(bool Reussie, string? Message = null, Guid? Id = null)
{
    public static readonly Reponse Ok = new(true);
}

/// <summary>Résultat d'une tentative de connexion.</summary>
public sealed record ResultatConnexion(bool Reussie, bool CodeRequis, string? Message);
/// <summary>Un message reçu par le formulaire de contact.</summary>
public sealed record MessageContactApi(
    Guid Id, string Nom, string Email, SujetContact Sujet, string Message, DateTimeOffset RecuLe, bool EstLu);
/// <summary>Ce qui mérite l'attention du bureau (mêmes noms que dans l'API).</summary>
public enum TypeATraiter { ProjetEnLigneSansPhoto, AucuneCampagneALaUne, ProjetBrouillon, ActualiteBrouillon }

public sealed record PointATraiterApi(TypeATraiter Type, Guid? Id, string? Titre);

/// <summary>L'accueil de l'espace admin : chiffres clés, points à traiter, derniers messages.</summary>
public sealed record TableauDeBordApi(
    int MessagesNonLus,
    IReadOnlyList<MessageContactApi> DerniersMessages,
    int ProjetsEnLigne,
    int ProjetsBrouillons,
    int ActualitesEnLigne,
    int ActualitesBrouillons,
    int CampagnesEnCours,
    decimal MontantCollecteEnCours,
    IReadOnlyList<PointATraiterApi> ATraiter);

public sealed record NombreMessagesApi(int Nombre);