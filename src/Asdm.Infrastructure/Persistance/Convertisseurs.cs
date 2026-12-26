using Asdm.Domain.Valeurs;

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// Convertisseurs entre les objets-valeurs du Domaine et les colonnes SQL.
/// À la lecture, on repasse par les fabriques du Domaine : une valeur relue est aussi vérifiée qu'une valeur saisie.
/// </summary>
internal static class Convertisseurs
{
    public static readonly ValueConverter<Slug, string> Slug =
        new(slug => slug.Valeur, texte => Domain.Valeurs.Slug.DepuisTitre(texte));

    public static readonly ValueConverter<Email, string> Email =
        new(email => email.Valeur, texte => Domain.Valeurs.Email.Creer(texte));

    public static readonly ValueConverter<LienHelloAsso, string> LienHelloAsso =
        new(lien => lien.Url.AbsoluteUri, texte => Domain.Valeurs.LienHelloAsso.Creer(texte));

    public static readonly ValueConverter<Montant, decimal> Montant =
        new(montant => montant.Euros, euros => Domain.Valeurs.Montant.EnEuros(euros));
}