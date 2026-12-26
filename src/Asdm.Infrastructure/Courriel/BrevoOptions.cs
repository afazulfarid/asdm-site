namespace Asdm.Infrastructure.Courriel;

/// <summary>
/// Réglages du service d'e-mails Brevo (section « Brevo »).
/// </summary>
/// <remarks>
/// La clé d'API est un SECRET : elle n'est jamais dans appsettings.json ni dans Git.
/// En local : <c>dotnet user-secrets set "Brevo:CleApi" "xkeysib-…" --project src/Asdm.Api</c> ;
/// sur Azure : un secret de Container Apps (module 11).
/// </remarks>
public sealed class BrevoOptions
{
    public const string Section = "Brevo";

    public string CleApi { get; set; } = "";

    /// <summary>Adresse d'expédition, validée dans le compte Brevo (sinon Brevo refuse l'envoi).</summary>
    public string EmailExpediteur { get; set; } = "";

    public string NomExpediteur { get; set; } = "Site de l'ASDM";

    public Uri UrlApi { get; set; } = new("https://api.brevo.com/v3/");

    /// <summary>Sans clé ou sans expéditeur, on ne peut rien envoyer : l'API utilise alors <see cref="EmailNonEnvoye"/>.</summary>
    public bool EstConfigure => !string.IsNullOrWhiteSpace(CleApi) && !string.IsNullOrWhiteSpace(EmailExpediteur);
}