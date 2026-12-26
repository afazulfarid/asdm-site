using Asdm.Application.Actualites;
using Asdm.Application.Commun;
using Asdm.Domain.Actualites;
using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance.Depots;

internal sealed class ActualiteDepot(AsdmDbContext db) : IActualiteReader, IActualiteAdminReader, IActualiteWriter
{
    public async Task<Page<ActualiteResume>> ListerPublieesAsync(int numero, int taille, CancellationToken annulation)
    {
        IQueryable<Actualite> publiees = db.Actualites.AsNoTracking().Where(a => a.Statut == StatutPublication.Publie);

        int total = await publiees.CountAsync(annulation);

        // Projection (Select) : SQL Server ne renvoie que les colonnes utiles, et seulement le DÉBUT
        // du texte (SUBSTRING), pas les 20 000 caractères possibles de chaque actualité.
        var lignes = await publiees
            .OrderByDescending(a => a.PublieLe)
            .ThenBy(a => a.Id)
            .Skip((numero - 1) * taille)
            .Take(taille)
            .Select(a => new { a.Id, a.Slug, a.Titre, Debut = a.Contenu.Substring(0, Extrait.LongueurMax + 50), a.PublieLe })
            .ToListAsync(annulation);

        return new Page<ActualiteResume>(
            [.. lignes.Select(l => new ActualiteResume(l.Id, l.Slug.Valeur, l.Titre, Extrait.Depuis(l.Debut), l.PublieLe))],
            numero,
            taille,
            total);
    }

    public async Task<ActualiteDetail?> TrouverPublieeParSlugAsync(string slug, CancellationToken annulation)
    {
        Slug valeur;
        try
        {
            valeur = Slug.DepuisTitre(slug);
        }
        catch (DomaineException)
        {
            return null;
        }

        if (valeur.Valeur != slug)
        {
            return null; // seule la forme exacte de l'adresse correspond à une page
        }

        return await db.Actualites.AsNoTracking()
            .Where(a => a.Slug == valeur && a.Statut == StatutPublication.Publie)
            .Select(a => new ActualiteDetail(a.Id, a.Slug.Valeur, a.Titre, a.Contenu, a.PublieLe))
            .FirstOrDefaultAsync(annulation);
    }

    // ---------- Espace admin ----------

    public async Task<IReadOnlyList<ActualiteAdminResume>> ListerToutesAsync(CancellationToken annulation)
    {
        var lignes = await db.Actualites.AsNoTracking()
            .Select(a => new { a.Id, a.Slug, a.Titre, a.Statut, a.PublieLe })
            .ToListAsync(annulation);

        return [.. lignes
            .OrderByDescending(l => l.Id) // Guid version 7 : les plus récentes d'abord
            .Select(l => new ActualiteAdminResume(l.Id, l.Slug.Valeur, l.Titre, l.Statut, l.PublieLe))];
    }

    async Task<ActualiteAdmin?> IActualiteAdminReader.TrouverAsync(Guid id, CancellationToken annulation)
    {
        Actualite? actualite = await db.Actualites.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, annulation);
        return actualite is null
            ? null
            : new ActualiteAdmin(actualite.Id, actualite.Slug.Valeur, actualite.Titre, actualite.Contenu, actualite.Statut, actualite.PublieLe);
    }

    public Task<bool> SlugExisteAsync(Slug slug, Guid? saufActualite, CancellationToken annulation) =>
        db.Actualites.AnyAsync(a => a.Slug == slug && (saufActualite == null || a.Id != saufActualite), annulation);

    Task<Actualite?> IActualiteWriter.TrouverAsync(Guid id, CancellationToken annulation) =>
        db.Actualites.FirstOrDefaultAsync(a => a.Id == id, annulation);

    public void Ajouter(Actualite actualite) => db.Actualites.Add(actualite);

    public void Supprimer(Actualite actualite) => db.Actualites.Remove(actualite);
}