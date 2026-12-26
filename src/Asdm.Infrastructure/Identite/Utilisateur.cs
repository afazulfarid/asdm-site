using Microsoft.AspNetCore.Identity;

namespace Asdm.Infrastructure.Identite;

/// <summary>
/// Un compte de membre du bureau (ASP.NET Core Identity). Clé de type Guid, comme les entités du site.
/// </summary>
/// <remarks>
/// Ce n'est PAS une entité du Domaine : se connecter est une affaire technique, pas une règle de l'association.
/// Identity gère tout : mot de passe haché (jamais stocké en clair), verrouillage, double authentification.
/// </remarks>
public sealed class Utilisateur : IdentityUser<Guid>
{
}