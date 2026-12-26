namespace Asdm.Client.Admin;

/// <summary>
/// Le nombre de messages non lus, partagé entre le menu (badge) et la page des messages.
/// </summary>
/// <remarks>
/// Scoped dans Blazor WebAssembly = une seule instance pour tout l'onglet du navigateur.
/// Quand la page des messages marque un message comme lu, elle demande un nouveau compte :
/// l'événement <see cref="Change"/> prévient le menu, qui se redessine.
/// </remarks>
public sealed class CompteurMessages(ApiAdmin api)
{
    public int NonLus { get; private set; }

    public event Action? Change;

    public async Task RafraichirAsync()
    {
        try
        {
            NonLus = await api.CompterMessagesNonLusAsync();
            Change?.Invoke();
        }
        catch (HttpRequestException)
        {
            // Un badge pas à jour n'est pas grave : on garde l'ancien chiffre, sans gêner la page.
        }
    }
}