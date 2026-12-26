namespace Asdm.Application.Commun;

/// <summary>Les erreurs qui reviennent dans plusieurs cas d'usage, écrites une seule fois.</summary>
internal static class Erreurs
{
    public static readonly Erreur ProjetIntrouvable = Erreur.Introuvable("Ce projet n'existe pas.");

    public static readonly Erreur ActualiteIntrouvable = Erreur.Introuvable("Cette actualité n'existe pas.");

    public static readonly Erreur CampagneIntrouvable = Erreur.Introuvable("Cette campagne n'existe pas.");

    public static readonly Erreur MessageIntrouvable = Erreur.Introuvable("Ce message n'existe pas.");
}