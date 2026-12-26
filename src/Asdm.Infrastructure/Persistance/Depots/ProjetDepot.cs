using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Commun;
using Asdm.Domain.Projets;
using Asdm.Domain.Valeurs;
using Asdm.Infrastructure.Persistance.Configurations;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance.Depots;

/// <summary>
/// Implémente les deux interfaces de la couche Application avec EF Core.
/// Une seule classe, mais chaque appelant ne voit que l'interface dont il a besoin.
/// </summary>
internal sealed class ProjetDepot(AsdmDbContext db) : IProjetReader, IProjetWriter, IProjetAdminReader
{
    // ---------- Lecture (site public) : AsNoTracking, car on ne modifiera rien ----------

    public async Task<Page<ProjetResume>> ListerPubliesAsync(int numero, int taille, CancellationToken annulation)
    {
        IQueryable<Projet> publies = db.Projets.AsNoTracking().Where(p => p.Statut == StatutPublication.Publie);

        int total = await publies.CountAsync(annulation);
        List<Projet> projets = await AvecPhotos(publies)
            .OrderByDescending(p => p.PublieLe)
            .ThenBy(p => p.Id) // ordre stable : deux projets publiés au même instant ne changent pas de page
            .Skip((numero - 1) * taille)
            .Take(taille)
            .AsSplitQuery() // une requête pour les projets, une pour leurs photos : pas de lignes dupliquées
            .ToListAsync(annulation);

        return new Page<ProjetResume>([.. projets.Select(VersResume)], numero, taille, total);
    }

    public async Task<ProjetDetail?> TrouverPublieParSlugAsync(string slug, CancellationToken annulation)
    {
        Slug? valeur = SlugOuNull(slug);
        if (valeur is null)
        {
            return null;
        }

        Projet? projet = await AvecPhotos(db.Projets.AsNoTracking())
            .FirstOrDefaultAsync(p => p.Slug == valeur && p.Statut == StatutPublication.Publie, annulation);

        return projet is null ? null : VersDetail(projet);
    }

    public Task<bool> SlugExisteAsync(Slug slug, Guid? saufProjet, CancellationToken annulation) =>
        db.Projets.AnyAsync(p => p.Slug == slug && (saufProjet == null || p.Id != saufProjet), annulation);

    // ---------- Écriture (espace admin) : entité suivie par EF Core, enregistrée par IUniteDeTravail ----------

    public Task<Projet?> TrouverAsync(Guid id, CancellationToken annulation) =>
        AvecPhotos(db.Projets).FirstOrDefaultAsync(p => p.Id == id, annulation);

    public void Ajouter(Projet projet) => db.Projets.Add(projet);

    public void Supprimer(Projet projet) => db.Projets.Remove(projet); // ses photos partent avec lui (cascade)

    // ---------- Lecture admin : tous les statuts, sans cache ----------

    public async Task<IReadOnlyList<ProjetAdminResume>> ListerTousAsync(CancellationToken annulation)
    {
        var lignes = await db.Projets.AsNoTracking()
            .Select(p => new { p.Id, p.Slug, p.Titre, p.Domaine, p.Statut, p.PublieLe, NombrePhotos = p.Photos.Count })
            .ToListAsync(annulation);

        // Les identifiants (Guid version 7) croissent avec le temps : les plus récents d'abord.
        // Tri fait en C#, car SQL Server ne range pas les Guid dans cet ordre.
        return [.. lignes
            .OrderByDescending(l => l.Id)
            .Select(l => new ProjetAdminResume(l.Id, l.Slug.Valeur, l.Titre, l.Domaine, l.Statut, l.PublieLe, l.NombrePhotos))];
    }

    async Task<ProjetAdmin?> IProjetAdminReader.TrouverAsync(Guid id, CancellationToken annulation)
    {
        Projet? projet = await AvecPhotos(db.Projets.AsNoTracking()).FirstOrDefaultAsync(p => p.Id == id, annulation);
        return projet is null
            ? null
            : new ProjetAdmin(
                projet.Id, projet.Slug.Valeur, projet.Titre, projet.Resume, projet.Description, projet.Domaine,
                projet.Statut, projet.PublieLe, [.. projet.Photos.Select(VersPhoto)]);
    }

    // ---------- Outils ----------

    /// <summary>Charge les photos dans leur ordre d'affichage (colonne cachée « Ordre »).</summary>
    private static IQueryable<Projet> AvecPhotos(IQueryable<Projet> requete) =>
        requete.Include(p => p.Photos.OrderBy(photo => EF.Property<int>(photo, ProjetConfiguration.ColonneOrdre)));

    /// <summary>Une adresse tapée à la main (« Puits-D-Eau ») ne correspond à aucune page : seule la forme exacte compte.</summary>
    private static Slug? SlugOuNull(string texte)
    {
        try
        {
            Slug slug = Slug.DepuisTitre(texte);
            return slug.Valeur == texte ? slug : null;
        }
        catch (DomaineException)
        {
            return null;
        }
    }

    private static PhotoDto VersPhoto(Photo photo) => new(photo.Id, photo.Url, photo.TexteAlternatif);

    private static ProjetResume VersResume(Projet p) => new(
        p.Id, p.Slug.Valeur, p.Titre, p.Resume, p.Domaine,
        p.Photos.Count > 0 ? VersPhoto(p.Photos[0]) : null,
        p.PublieLe);

    private static ProjetDetail VersDetail(Projet p) => new(
        p.Id, p.Slug.Valeur, p.Titre, p.Resume, p.Description, p.Domaine,
        [.. p.Photos.Select(VersPhoto)],
        p.PublieLe);
}