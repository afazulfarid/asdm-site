using Asdm.Application.Commun;
using Asdm.Domain.Actualites;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Projets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// Vide le cache public après chaque enregistrement qui touche un contenu affiché sur le site.
/// </summary>
/// <remarks>
/// <para>
/// Un intercepteur EF Core est appelé à chaque <c>SaveChanges</c>, quel que soit le cas d'usage :
/// personne ne peut « oublier » d'invalider le cache en écrivant un nouveau cas d'usage.
/// </para>
/// <para>
/// Deux temps : AVANT l'enregistrement, on note ce qui change (projets ? campagnes ?) ;
/// APRÈS, et seulement s'il a réussi, on efface les entrées de cache correspondantes.
/// Effacer avant aurait laissé une fenêtre où un visiteur remettait l'ancienne version en cache.
/// </para>
/// <para>Une instance par requête (scoped) : la liste des étiquettes notées n'est pas partagée.</para>
/// </remarks>
internal sealed class InvalidationCache(HybridCache cache) : SaveChangesInterceptor
{
    private readonly HashSet<string> _aEffacer = [];

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        NoterLesChangements(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        // CancellationToken.None : l'enregistrement est fait, le cache DOIT être vidé même si le visiteur a fermé la page.
        await cache.RemoveByTagAsync(_aEffacer, CancellationToken.None);
        _aEffacer.Clear();
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _aEffacer.Clear(); // rien n'a été enregistré : le cache est toujours juste
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    // Les mêmes étapes pour SaveChanges (version non asynchrone), pour ne jamais laisser passer une modification.
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        NoterLesChangements(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        cache.RemoveByTagAsync(_aEffacer, CancellationToken.None).AsTask().GetAwaiter().GetResult();
        _aEffacer.Clear();
        return base.SavedChanges(eventData, result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _aEffacer.Clear();
        base.SaveChangesFailed(eventData);
    }

    private void NoterLesChangements(DbContext? db)
    {
        if (db is null)
        {
            return;
        }

        // Entries() détecte d'abord les changements faits sur les entités suivies.
        foreach (var entree in db.ChangeTracker.Entries())
        {
            if (entree.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && EtiquetteDe(entree.Entity) is { } etiquette)
            {
                _aEffacer.Add(etiquette);
            }
        }
    }

    /// <summary>Quelle partie du site affiche cette entité ? (Les messages de contact ne sont jamais en cache.)</summary>
    private static string? EtiquetteDe(object entite) => entite switch
    {
        Projet or Photo => CachePublic.TagProjets,
        Actualite => CachePublic.TagActualites,
        Campagne => CachePublic.TagCampagnes,
        _ => null,
    };
}