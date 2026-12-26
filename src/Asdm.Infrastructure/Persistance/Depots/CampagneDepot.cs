using Asdm.Application.Campagnes;
using Asdm.Domain.Campagnes;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance.Depots;

internal sealed class CampagneDepot(AsdmDbContext db) : ICampagneReader, ICampagneWriter, ICampagneAdminReader
{
    public async Task<IReadOnlyList<CampagneDto>> ListerActivesAsync(CancellationToken annulation)
    {
        List<Campagne> campagnes = await db.Campagnes.AsNoTracking()
            .Where(c => !c.EstCloturee)
            .OrderByDescending(c => c.EstMiseEnAvant)
            .ThenBy(c => c.Nom)
            .ToListAsync(annulation);

        return [.. campagnes.Select(VersDto)];
    }

    public Task<Campagne?> TrouverAsync(Guid id, CancellationToken annulation) =>
        db.Campagnes.FirstOrDefaultAsync(c => c.Id == id, annulation);

    public async Task<IReadOnlyList<Campagne>> ListerMisesEnAvantAsync(CancellationToken annulation) =>
        await db.Campagnes.Where(c => c.EstMiseEnAvant).ToListAsync(annulation);

    public void Ajouter(Campagne campagne) => db.Campagnes.Add(campagne);

    public async Task<IReadOnlyList<CampagneAdmin>> ListerToutesAsync(CancellationToken annulation)
    {
        List<Campagne> campagnes = await db.Campagnes.AsNoTracking()
            .OrderBy(c => c.EstCloturee)
            .ThenByDescending(c => c.EstMiseEnAvant)
            .ThenBy(c => c.Nom)
            .ToListAsync(annulation);

        return [.. campagnes.Select(c => new CampagneAdmin(
            c.Id, c.Type, c.Nom, c.Description, c.Lien.Url, c.Objectif?.Euros, c.Compteur.MontantCollecte.Euros,
            c.Compteur.Participants, c.Compteur.MisAJourLe, c.EstMiseEnAvant, c.EstCloturee))];
    }

    private static CampagneDto VersDto(Campagne c) => new(
        c.Id,
        c.Type,
        c.Nom,
        c.Description,
        c.Lien.Url,
        c.Objectif?.Euros,
        c.Compteur.MontantCollecte.Euros,
        c.Compteur.Participants,
        c.Pourcentage,
        c.EstMiseEnAvant);
}