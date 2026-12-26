namespace Asdm.Application.Abstractions;

/// <summary>
/// Enregistre en une seule fois toutes les modifications d'un cas d'usage (unité de travail).
/// Soit tout est enregistré, soit rien : jamais un projet modifié à moitié en base.
/// </summary>
/// <remarks>Implémentée au module 5 par EF Core (DbContext.SaveChangesAsync).</remarks>
public interface IUniteDeTravail
{
    Task EnregistrerAsync(CancellationToken annulation);
}