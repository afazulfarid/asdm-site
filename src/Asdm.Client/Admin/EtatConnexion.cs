using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;

namespace Asdm.Client.Admin;

/// <summary>
/// Dit à Blazor QUI est connecté, en demandant à l'API (« /api/auth/moi »).
/// Les pages marquées [Authorize] et le composant AuthorizeView s'en servent.
/// </summary>
/// <remarks>
/// Ce n'est qu'un confort d'affichage : un visiteur peut modifier le code qui tourne dans son navigateur.
/// La vraie protection est dans l'API, qui vérifie le jeton et les droits à CHAQUE requête.
/// </remarks>
public sealed class EtatConnexion : AuthenticationStateProvider
{
    public const string ClaimSession = "session";
    public const string SessionVerifiee = "verifiee";
    public const string PolitiqueBureau = "Bureau";

    private static readonly AuthenticationState Anonyme = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly ApiAdmin _api;
    private Task<AuthenticationState>? _etat;

    public EtatConnexion(ApiAdmin api, SessionBureau session)
    {
        _api = api;
        session.Changee += () =>
        {
            _etat = null;
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        };
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _etat ??= LireAsync();

    private async Task<AuthenticationState> LireAsync()
    {
        ProfilApi? profil = await _api.LireProfilAsync(); // null : pas de session, ou session expirée
        if (profil is null)
        {
            return Anonyme;
        }

        List<Claim> claims = [new(ClaimTypes.Name, profil.Email)];
        claims.AddRange(profil.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
        if (profil.SessionVerifiee)
        {
            claims.Add(new Claim(ClaimSession, SessionVerifiee));
        }

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "asdm")));
    }
}