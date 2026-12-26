namespace Asdm.Domain.Tests;

/// <summary>Dates fixes pour les tests : un test doit donner le même résultat aujourd'hui et dans dix ans.</summary>
internal static class Dates
{
    public static readonly DateTimeOffset Aujourdhui = new(2027, 3, 15, 10, 0, 0, TimeSpan.FromHours(1));
}