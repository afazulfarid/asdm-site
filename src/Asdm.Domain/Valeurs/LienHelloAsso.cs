using Asdm.Domain.Commun;

namespace Asdm.Domain.Valeurs;

/// <summary>
/// Objet-valeur : un lien vers une page HelloAsso (campagne de dons, billetterie…).
/// </summary>
/// <remarks>
/// Sécurité : HelloAsso est la seule voie de paiement du site. En refusant tout autre domaine,
/// même un compte admin piraté ne peut pas rediriger les donateurs vers une fausse page de paiement.
/// </remarks>
public sealed record LienHelloAsso
{
    public const int LongueurMax = 500;

    // Le site réel et le bac à sable utilisé pour les tests (module 9).
    private static readonly string[] DomainesAutorises = ["helloasso.com", "helloasso-sandbox.com"];

    private LienHelloAsso(Uri url) => Url = url;

    public Uri Url { get; }

    public static LienHelloAsso Creer(string? lien)
    {
        string texte = Garde.TexteObligatoire(lien, "Le lien HelloAsso", LongueurMax);

        bool valide =
            Uri.TryCreate(texte, UriKind.Absolute, out Uri? url)
            && url.Scheme == Uri.UriSchemeHttps
            && DomainesAutorises.Any(domaine => EstDuDomaine(url.Host, domaine));

        return valide
            ? new LienHelloAsso(url!)
            : throw new DomaineException(
                "Le lien doit être une adresse https de HelloAsso (par exemple https://www.helloasso.com/associations/…).");
    }

    public override string ToString() => Url.AbsoluteUri;

    // « www.helloasso.com » est accepté, « helloasso.com.pirate.fr » ou « fauxhelloasso.com » ne le sont pas.
    private static bool EstDuDomaine(string hote, string domaine) =>
        hote.Equals(domaine, StringComparison.OrdinalIgnoreCase)
        || hote.EndsWith("." + domaine, StringComparison.OrdinalIgnoreCase);
}