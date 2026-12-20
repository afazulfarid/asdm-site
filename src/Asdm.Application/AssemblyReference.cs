namespace Asdm.Application;

/// <summary>
/// Repère de l'assembly <c>Asdm.Application</c>. Il sert à la retrouver par réflexion
/// (tests d'architecture, enregistrement automatique des services).
/// </summary>
public static class AssemblyReference
{
    public static readonly System.Reflection.Assembly Assembly = typeof(AssemblyReference).Assembly;
}
