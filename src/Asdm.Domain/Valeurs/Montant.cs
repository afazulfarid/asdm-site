using System.Globalization;

using Asdm.Domain.Commun;

namespace Asdm.Domain.Valeurs;

/// <summary>
/// Objet-valeur : une somme en euros, jamais négative, au centime près.
/// Un <c>decimal</c> seul accepterait -12,345 € ; ce type rend ces valeurs impossibles.
/// </summary>
public readonly record struct Montant
{
    private Montant(decimal euros) => Euros = euros;

    public decimal Euros { get; }

    public static Montant Zero => default;

    public static Montant EnEuros(decimal euros)
    {
        if (euros < 0)
        {
            throw new DomaineException("Un montant ne peut pas être négatif.");
        }

        if (decimal.Round(euros, 2) != euros)
        {
            throw new DomaineException("Un montant s'exprime au centime près (2 décimales au plus).");
        }

        return new Montant(euros);
    }

    /// <summary>Affichage français : « 1 840,00 € ».</summary>
    public override string ToString() => Euros.ToString("C", CultureInfo.GetCultureInfo("fr-FR"));
}