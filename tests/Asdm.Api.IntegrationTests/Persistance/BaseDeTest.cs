using Asdm.Infrastructure;
using Asdm.Infrastructure.Persistance;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Persistance;

/// <summary>
/// Une vraie base SQL Server, créée pour la série de tests puis supprimée.
/// Elle est construite avec les MIGRATIONS (pas EnsureCreated) : les tests vérifient donc aussi qu'elles fonctionnent.
/// </summary>
/// <remarks>
/// Le nom de la base est unique (voir <see cref="ChaineDeTest"/>).
/// Au module 10, Testcontainers lancera SQL Server dans Docker, pour la CI.
/// </remarks>
public sealed class BaseDeTest : IAsyncLifetime
{
    private ServiceProvider? _services;

    public string ChaineConnexion { get; } = ChaineDeTest.Nouvelle();

    public async Task InitializeAsync()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddInfrastructure(ChaineConnexion);
        _services = services.BuildServiceProvider();

        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AsdmDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_services is null)
        {
            return;
        }

        await using (AsyncServiceScope scope = _services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AsdmDbContext>().Database.EnsureDeletedAsync();
        }

        await _services.DisposeAsync();
    }

    /// <summary>
    /// Une « requête » simulée : un scope = un DbContext neuf, comme une requête HTTP.
    /// Écrire dans un scope et relire dans un autre prouve que les données viennent bien de la base,
    /// et pas de la mémoire d'EF Core.
    /// </summary>
    public async Task<T> DansUnScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using AsyncServiceScope scope = _services!.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task DansUnScopeAsync(Func<IServiceProvider, Task> action) =>
        DansUnScopeAsync(async sp =>
        {
            await action(sp);
            return true;
        });
}

/// <summary>Tous les tests de persistance partagent une seule base (la créer prend quelques secondes).</summary>
[CollectionDefinition(Nom)]
public sealed class CollectionPersistance : ICollectionFixture<BaseDeTest>
{
    public const string Nom = "Persistance";
}