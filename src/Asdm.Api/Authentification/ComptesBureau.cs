using System.Security.Cryptography;

using Asdm.Infrastructure.Identite;

using Microsoft.AspNetCore.Identity;

namespace Asdm.Api.Authentification;

/// <summary>
/// Commandes de gestion des comptes du bureau, lancées sur le serveur (jamais depuis le site) :
/// <code>
/// dotnet run --project src/Asdm.Api -- creer-compte-bureau prenom.nom@exemple.fr
/// dotnet run --project src/Asdm.Api -- reinitialiser-compte-bureau prenom.nom@exemple.fr
/// </code>
/// </summary>
/// <remarks>
/// Le mot de passe provisoire est TIRÉ AU SORT et affiché une seule fois : il n'est écrit nulle part dans le code.
/// La réinitialisation sert en cas de mot de passe oublié ou de téléphone perdu : nouveau mot de passe,
/// double authentification à reconfigurer, et toutes les sessions ouvertes sont fermées.
/// </remarks>
internal static class ComptesBureau
{
    private const string Creer = "creer-compte-bureau";
    private const string Reinitialiser = "reinitialiser-compte-bureau";

    // Sans caractères qui se confondent (l/1, O/0) : le mot de passe est recopié à la main.
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    public static bool EstUneCommande(string[] args) => args is [Creer or Reinitialiser, ..];

    public static async Task<int> ExecuterAsync(IServiceProvider services, string[] args)
    {
        if (args is not [string commande, string email])
        {
            Console.Error.WriteLine($"Usage : {Creer} <adresse e-mail>   ou   {Reinitialiser} <adresse e-mail>");
            return 1;
        }

        await using AsyncServiceScope scope = services.CreateAsyncScope();
        UserManager<Utilisateur> comptes = scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();
        RoleManager<IdentityRole<Guid>> roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        (bool reussi, string message) = commande == Creer
            ? await CreerAsync(comptes, roles, email)
            : await ReinitialiserAsync(comptes, email);

        (reussi ? Console.Out : Console.Error).WriteLine(message);
        return reussi ? 0 : 1;
    }

    /// <summary>Crée un compte membre du bureau. Renvoie le mot de passe provisoire dans le message.</summary>
    internal static async Task<(bool Reussi, string Message)> CreerAsync(
        UserManager<Utilisateur> comptes, RoleManager<IdentityRole<Guid>> roles, string email)
    {
        if (!await roles.RoleExistsAsync(Roles.Bureau))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(Roles.Bureau));
        }

        Utilisateur utilisateur = new() { UserName = email, Email = email, EmailConfirmed = true };
        string motDePasse = GenererMotDePasse();
        IdentityResult creation = await comptes.CreateAsync(utilisateur, motDePasse);
        if (!creation.Succeeded)
        {
            return (false, string.Join(" ", creation.Errors.Select(e => e.Description)));
        }

        await comptes.AddToRoleAsync(utilisateur, Roles.Bureau);
        return (true, Consignes(email, motDePasse, "Compte créé"));
    }

    internal static async Task<(bool Reussi, string Message)> ReinitialiserAsync(UserManager<Utilisateur> comptes, string email)
    {
        if (await comptes.FindByEmailAsync(email) is not { } utilisateur)
        {
            return (false, $"Aucun compte avec l'adresse « {email} ».");
        }

        string motDePasse = GenererMotDePasse();
        string jeton = await comptes.GeneratePasswordResetTokenAsync(utilisateur);
        IdentityResult changement = await comptes.ResetPasswordAsync(utilisateur, jeton, motDePasse);
        if (!changement.Succeeded)
        {
            return (false, string.Join(" ", changement.Errors.Select(e => e.Description)));
        }

        await comptes.SetTwoFactorEnabledAsync(utilisateur, false);
        await comptes.ResetAuthenticatorKeyAsync(utilisateur); // l'ancien téléphone ne génère plus de codes valables
        await comptes.SetLockoutEndDateAsync(utilisateur, null);
        await comptes.ResetAccessFailedCountAsync(utilisateur);
        await comptes.UpdateSecurityStampAsync(utilisateur); // ferme toutes les sessions ouvertes
        return (true, Consignes(email, motDePasse, "Compte réinitialisé"));
    }

    /// <summary>Quatre groupes de cinq caractères tirés au hasard (générateur cryptographique) : environ 100 bits.</summary>
    internal static string GenererMotDePasse() =>
        string.Join('-', Enumerable.Range(0, 4).Select(_ => RandomNumberGenerator.GetString(Alphabet, 5)));

    private static string Consignes(string email, string motDePasse, string titre) => $"""
        {titre} : {email}
        Mot de passe provisoire (affiché une seule fois) : {motDePasse}

        Transmettez-le à la personne de vive voix ou par un autre moyen que l'e-mail.
        À sa première connexion sur /admin, elle devra configurer la double authentification,
        puis choisir son propre mot de passe.
        """;
}