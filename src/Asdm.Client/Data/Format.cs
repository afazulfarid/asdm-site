using System.Globalization;

namespace Asdm.Client.Data;

/// <summary>Mise en forme française des montants et des dates.</summary>
public static class Format
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static string Euros(decimal montant) => montant.ToString("#,0 €", Fr);

    public static string Date(DateTime date) => date.ToString("dddd d MMMM yyyy", Fr);

    public static string Heure(DateTime date) => date.ToString("HH'h'mm", Fr);

    /// <summary>« 15 mars 2027 », à l'heure du visiteur (l'API envoie les dates en UTC).</summary>
    public static string DateCourte(DateTimeOffset date) => date.ToLocalTime().ToString("d MMMM yyyy", Fr);
}