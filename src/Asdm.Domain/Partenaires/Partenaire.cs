using Asdm.Domain.Commun;

namespace Asdm.Domain.Partenaires;

/// <summary>Une entreprise, collectivité ou fondation affichée sur le mur des partenaires.</summary>
public sealed class Partenaire : Entite
{
    public const int NomLongueurMax = 120;

    private Partenaire(string nom, Uri logo, Uri? siteWeb, int ordre)
    {
        Nom = nom;
        Logo = logo;
        SiteWeb = siteWeb;
        Ordre = ordre;
    }

    public string Nom { get; private set; }

    public Uri Logo { get; private set; }

    public Uri? SiteWeb { get; private set; }

    /// <summary>Position sur le mur des partenaires : les plus petits d'abord.</summary>
    public int Ordre { get; private set; }

    public static Partenaire Creer(string? nom, Uri logo, Uri? siteWeb, int ordre)
    {
        (string n, Uri l, Uri? s, int o) = Valider(nom, logo, siteWeb, ordre);
        return new Partenaire(n, l, s, o);
    }

    public void Modifier(string? nom, Uri logo, Uri? siteWeb, int ordre) =>
        (Nom, Logo, SiteWeb, Ordre) = Valider(nom, logo, siteWeb, ordre);

    private static (string, Uri, Uri?, int) Valider(string? nom, Uri logo, Uri? siteWeb, int ordre)
    {
        if (ordre < 0)
        {
            throw new DomaineException("L'ordre d'affichage ne peut pas être négatif.");
        }

        return (
            Garde.TexteObligatoire(nom, "Le nom", NomLongueurMax),
            Garde.UrlHttps(logo, "L'adresse du logo"),
            siteWeb is null ? null : Garde.UrlHttps(siteWeb, "L'adresse du site web"),
            ordre);
    }
}