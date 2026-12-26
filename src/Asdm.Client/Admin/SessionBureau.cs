using System.Text.Json;

using Microsoft.JSInterop;

namespace Asdm.Client.Admin;

/// <summary>Les jetons renvoyés par l'API à la connexion.</summary>
public sealed record JetonsApi(string AccessToken, string RefreshToken);

/// <summary>
/// Garde les jetons de connexion du bureau dans le « sessionStorage » du navigateur.
/// </summary>
/// <remarks>
/// sessionStorage plutôt que localStorage : les jetons disparaissent quand on ferme l'onglet.
/// Sur un ordinateur partagé, la session ne reste donc pas ouverte pour la personne suivante.
/// </remarks>
public sealed class SessionBureau(IJSRuntime js)
{
    private const string Cle = "asdm.session";

    private JetonsApi? _jetons;
    private bool _chargee;

    /// <summary>Prévient l'état de connexion quand on se connecte ou se déconnecte.</summary>
    public event Action? Changee;

    public async Task<JetonsApi?> LireAsync()
    {
        if (!_chargee)
        {
            string? texte = await js.InvokeAsync<string?>("sessionStorage.getItem", Cle);
            _jetons = texte is null ? null : JsonSerializer.Deserialize<JetonsApi>(texte);
            _chargee = true;
        }

        return _jetons;
    }

    public async Task EnregistrerAsync(JetonsApi jetons, bool prevenir = true)
    {
        _jetons = jetons;
        _chargee = true;
        await js.InvokeVoidAsync("sessionStorage.setItem", Cle, JsonSerializer.Serialize(jetons));
        if (prevenir)
        {
            Changee?.Invoke();
        }
    }

    public async Task EffacerAsync()
    {
        _jetons = null;
        _chargee = true;
        await js.InvokeVoidAsync("sessionStorage.removeItem", Cle);
        Changee?.Invoke();
    }
}