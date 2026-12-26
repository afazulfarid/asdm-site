namespace Asdm.Api.Authentification;

/// <summary>Les rôles des comptes. Un seul pour l'instant : le bureau de l'association.</summary>
public static class Roles
{
    public const string Bureau = "Bureau";
}

/// <summary>Les règles d'AUTORISATION (« a-t-il le droit ? »), utilisées par les endpoints.</summary>
public static class Politiques
{
    /// <summary>
    /// Espace admin : être membre du bureau ET s'être connecté AVEC la double authentification.
    /// </summary>
    /// <remarks>
    /// À la connexion, Identity ajoute au jeton une preuve de la méthode utilisée (« amr ») :
    /// « pwd » pour le mot de passe seul, « mfa » quand le code de l'application a aussi été vérifié.
    /// Un mot de passe volé ne suffit donc jamais pour modifier le site.
    /// </remarks>
    public const string Bureau = "Bureau";

    public const string ClaimMethode = "amr";
    public const string DoubleAuthentification = "mfa";
}