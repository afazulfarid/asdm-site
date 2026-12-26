using System.Security.Claims;

using Asdm.Infrastructure.Identite;

using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Asdm.Api.Authentification;

/// <summary>
/// AUTHENTIFICATION (« qui êtes-vous ? ») : connexion, renouvellement du jeton, double authentification.
/// </summary>
/// <remarks>
/// <para>
/// Volontairement, il n'y a PAS d'inscription : personne ne peut se créer un compte depuis Internet.
/// Les comptes du bureau sont créés par une commande sur le serveur (voir <see cref="ComptesBureau"/>).
/// </para>
/// <para>
/// À la connexion réussie, l'API renvoie un JETON d'accès (valable 30 minutes) et un jeton de renouvellement.
/// Le site l'envoie ensuite dans chaque requête (en-tête « Authorization: Bearer … »). Aucun cookie :
/// une autre page web ne peut donc pas agir à la place du bureau à son insu (attaque CSRF).
/// </para>
/// </remarks>
public static class AuthentificationEndpoints
{
    public sealed record DemandeConnexion(string Email, string MotDePasse, string? Code = null, string? CodeSecours = null);

    public sealed record DemandeRenouvellement(string JetonRenouvellement);

    /// <param name="SessionVerifiee">Vrai si cette connexion a utilisé la double authentification.</param>
    public sealed record Profil(string Email, IReadOnlyList<string> Roles, bool DoubleAuthentificationActive, bool SessionVerifiee);

    /// <param name="Cle">La clé à saisir dans l'application d'authentification (seulement tant qu'elle n'est pas activée).</param>
    /// <param name="AdresseApplication">La même clé sous forme d'adresse « otpauth:// », pour le QR code.</param>
    public sealed record ConfigurationDoubleAuthentification(bool Active, string? Cle, string? AdresseApplication);

    public sealed record CodeApplication(string Code);

    public sealed record CodesDeSecours(IReadOnlyList<string> Codes);

    public sealed record ChangementMotDePasse(string Actuel, string Nouveau);

    public static IEndpointRouteBuilder MapAuthentification(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder auth = app.MapGroup("/api/auth").WithTags("Connexion du bureau");

        auth.MapPost("/connexion", SeConnecter)
            .WithSummary("Connexion par e-mail et mot de passe, puis code de l'application d'authentification.");
        auth.MapPost("/renouvellement", Renouveler)
            .WithSummary("Échange le jeton de renouvellement contre de nouveaux jetons, sans redemander le mot de passe.");

        // Les routes suivantes demandent seulement d'être connecté (même sans double authentification) :
        // c'est ce qui permet à un nouveau membre de configurer son application d'authentification.
        auth.MapGet("/moi", LireProfil).RequireAuthorization()
            .WithSummary("Le compte connecté, ses rôles et l'état de sa double authentification.");
        auth.MapGet("/double-authentification", PreparerDoubleAuthentification).RequireAuthorization()
            .WithSummary("La clé à enregistrer dans l'application d'authentification.");
        auth.MapPost("/double-authentification", ActiverDoubleAuthentification).RequireAuthorization()
            .WithSummary("Active la double authentification après vérification d'un premier code. Renvoie les codes de secours.");
        auth.MapPost("/mot-de-passe", ChangerMotDePasse).RequireAuthorization()
            .WithSummary("Change le mot de passe du compte connecté.");

        return app;
    }

    private static async Task<Results<EmptyHttpResult, ProblemHttpResult>> SeConnecter(
        DemandeConnexion demande, SignInManager<Utilisateur> connexion)
    {
        // Jetons plutôt que cookies : c'est le gestionnaire « Bearer » qui écrira la réponse (les jetons).
        connexion.AuthenticationScheme = IdentityConstants.BearerScheme;

        SignInResult resultat = await connexion.PasswordSignInAsync(
            demande.Email, demande.MotDePasse, isPersistent: false, lockoutOnFailure: true);
        bool codeDemande = resultat.RequiresTwoFactor; // le mot de passe est juste, reste le code

        if (resultat.RequiresTwoFactor)
        {
            if (!string.IsNullOrWhiteSpace(demande.Code))
            {
                resultat = await connexion.TwoFactorAuthenticatorSignInAsync(Nettoyer(demande.Code), false, false);
            }
            else if (!string.IsNullOrWhiteSpace(demande.CodeSecours))
            {
                resultat = await connexion.TwoFactorRecoveryCodeSignInAsync(Nettoyer(demande.CodeSecours));
            }
            else
            {
                return Refus("Saisissez le code à 6 chiffres affiché par votre application d'authentification.", codeRequis: true);
            }
        }

        if (resultat.Succeeded)
        {
            return TypedResults.Empty; // les jetons sont déjà écrits dans la réponse
        }

        if (resultat.IsLockedOut)
        {
            return Refus("Trop d'essais incorrects : ce compte est bloqué pendant 15 minutes.");
        }

        return codeDemande
            ? Refus("Ce code est incorrect ou a expiré. Saisissez le code affiché en ce moment.", codeRequis: true)
            // Même message que le compte existe ou non : on ne révèle pas quelles adresses ont un compte.
            : Refus("Adresse e-mail ou mot de passe incorrect.");
    }

    private static async Task<Results<SignInHttpResult, UnauthorizedHttpResult>> Renouveler(
        DemandeRenouvellement demande,
        SignInManager<Utilisateur> connexion,
        IOptionsMonitor<BearerTokenOptions> optionsJetons,
        TimeProvider horloge)
    {
        var protection = optionsJetons.Get(IdentityConstants.BearerScheme).RefreshTokenProtector;
        var ticket = protection.Unprotect(demande.JetonRenouvellement);

        // Jeton illisible, expiré, ou compte modifié depuis (mot de passe changé, compte réinitialisé…) : refusé.
        if (ticket?.Properties.ExpiresUtc is not { } expiration
            || horloge.GetUtcNow() >= expiration
            || await connexion.ValidateSecurityStampAsync(ticket.Principal) is not { } utilisateur)
        {
            return TypedResults.Unauthorized();
        }

        ClaimsPrincipal principal = await connexion.CreateUserPrincipalAsync(utilisateur);

        // On garde la preuve de la double authentification faite à la connexion.
        foreach (Claim methode in ticket.Principal.FindAll(Politiques.ClaimMethode))
        {
            ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(Politiques.ClaimMethode, methode.Value));
        }

        return TypedResults.SignIn(principal, authenticationScheme: IdentityConstants.BearerScheme);
    }

    private static async Task<Results<Ok<Profil>, UnauthorizedHttpResult>> LireProfil(
        ClaimsPrincipal principal, UserManager<Utilisateur> comptes)
    {
        if (await comptes.GetUserAsync(principal) is not { } utilisateur)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(new Profil(
            utilisateur.Email ?? "",
            [.. await comptes.GetRolesAsync(utilisateur)],
            await comptes.GetTwoFactorEnabledAsync(utilisateur),
            principal.HasClaim(Politiques.ClaimMethode, Politiques.DoubleAuthentification)));
    }

    private static async Task<Results<Ok<ConfigurationDoubleAuthentification>, UnauthorizedHttpResult>> PreparerDoubleAuthentification(
        ClaimsPrincipal principal, UserManager<Utilisateur> comptes)
    {
        if (await comptes.GetUserAsync(principal) is not { } utilisateur)
        {
            return TypedResults.Unauthorized();
        }

        // Déjà active : on ne redonne JAMAIS la clé (quelqu'un qui n'aurait que le mot de passe pourrait la copier).
        if (await comptes.GetTwoFactorEnabledAsync(utilisateur))
        {
            return TypedResults.Ok(new ConfigurationDoubleAuthentification(true, null, null));
        }

        string? cle = await comptes.GetAuthenticatorKeyAsync(utilisateur);
        if (string.IsNullOrEmpty(cle))
        {
            await comptes.ResetAuthenticatorKeyAsync(utilisateur);
            cle = await comptes.GetAuthenticatorKeyAsync(utilisateur);
        }

        string compte = Uri.EscapeDataString($"ASDM:{utilisateur.Email}");
        string adresse = $"otpauth://totp/{compte}?secret={cle}&issuer=ASDM&digits=6";
        return TypedResults.Ok(new ConfigurationDoubleAuthentification(false, cle, adresse));
    }

    private static async Task<Results<Ok<CodesDeSecours>, ProblemHttpResult, UnauthorizedHttpResult>> ActiverDoubleAuthentification(
        CodeApplication demande, ClaimsPrincipal principal, UserManager<Utilisateur> comptes)
    {
        if (await comptes.GetUserAsync(principal) is not { } utilisateur)
        {
            return TypedResults.Unauthorized();
        }

        if (await comptes.GetTwoFactorEnabledAsync(utilisateur))
        {
            return Invalide("La double authentification est déjà activée sur ce compte.");
        }

        bool codeJuste = await comptes.VerifyTwoFactorTokenAsync(
            utilisateur, comptes.Options.Tokens.AuthenticatorTokenProvider, Nettoyer(demande.Code));
        if (!codeJuste)
        {
            return Invalide("Ce code est incorrect. Vérifiez que l'heure de votre téléphone est juste, puis saisissez le code affiché.");
        }

        await comptes.SetTwoFactorEnabledAsync(utilisateur, true);
        IEnumerable<string>? codes = await comptes.GenerateNewTwoFactorRecoveryCodesAsync(utilisateur, 8);
        return TypedResults.Ok(new CodesDeSecours([.. codes ?? []]));
    }

    private static async Task<Results<NoContent, ProblemHttpResult, UnauthorizedHttpResult>> ChangerMotDePasse(
        ChangementMotDePasse demande, ClaimsPrincipal principal, UserManager<Utilisateur> comptes)
    {
        if (await comptes.GetUserAsync(principal) is not { } utilisateur)
        {
            return TypedResults.Unauthorized();
        }

        IdentityResult resultat = await comptes.ChangePasswordAsync(utilisateur, demande.Actuel, demande.Nouveau);
        return resultat.Succeeded
            ? TypedResults.NoContent()
            : Invalide(string.Join(" ", resultat.Errors.Select(e => e.Description)));
    }

    /// <summary>Les applications affichent parfois « 123 456 » : on retire espaces et tirets.</summary>
    private static string Nettoyer(string code) => code.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);

    private static ProblemHttpResult Refus(string message, bool codeRequis = false) => TypedResults.Problem(
        detail: message,
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Connexion refusée",
        extensions: new Dictionary<string, object?> { ["codeRequis"] = codeRequis });

    private static ProblemHttpResult Invalide(string message) =>
        TypedResults.Problem(detail: message, statusCode: StatusCodes.Status400BadRequest, title: "Demande invalide");
}