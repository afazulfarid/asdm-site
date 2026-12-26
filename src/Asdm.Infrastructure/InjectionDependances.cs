using Asdm.Application.Abstractions;
using Asdm.Application.Actualites;
using Asdm.Application.Campagnes;
using Asdm.Application.Contact;
using Asdm.Application.Projets;
using Asdm.Infrastructure.Courriel;
using Asdm.Infrastructure.Persistance;
using Asdm.Infrastructure.Persistance.Depots;
using Asdm.Infrastructure.Photos;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Infrastructure;

/// <summary>
/// Branche les implémentations sur les interfaces de la couche Application.
/// L'API appelle <c>builder.Services.AddInfrastructure(chaine)</c> dans Program.cs :
/// c'est le SEUL endroit où l'API « voit » l'Infrastructure.
/// </summary>
public static class InjectionDependances
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string chaineConnexion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chaineConnexion);

        // Cache en mémoire du serveur. Une seule instance de l'API (offre gratuite) : pas besoin de Redis.
        services.AddHybridCache();
        services.AddScoped<InvalidationCache>();

        services.AddDbContext<AsdmDbContext>((sp, options) => options
            .UseSqlServer(
                chaineConnexion,
                // La base gratuite d'Azure se met en pause : la première connexion peut échouer le temps
                // qu'elle se réveille. EF Core réessaie alors automatiquement quelques fois.
                sql => sql.EnableRetryOnFailure())
            .AddInterceptors(sp.GetRequiredService<InvalidationCache>()));

        services.AddScoped<IUniteDeTravail>(sp => sp.GetRequiredService<AsdmDbContext>());

        // Une instance de dépôt par requête, exposée sous ses deux interfaces.
        services.AddScoped<ProjetDepot>();
        services.AddScoped<IProjetReader>(sp => sp.GetRequiredService<ProjetDepot>());
        services.AddScoped<IProjetWriter>(sp => sp.GetRequiredService<ProjetDepot>());
        services.AddScoped<IProjetAdminReader>(sp => sp.GetRequiredService<ProjetDepot>());

        services.AddScoped<ActualiteDepot>();
        services.AddScoped<IActualiteReader>(sp => sp.GetRequiredService<ActualiteDepot>());
        services.AddScoped<IActualiteAdminReader>(sp => sp.GetRequiredService<ActualiteDepot>());
        services.AddScoped<IActualiteWriter>(sp => sp.GetRequiredService<ActualiteDepot>());

        services.AddScoped<CampagneDepot>();
        services.AddScoped<ICampagneReader>(sp => sp.GetRequiredService<CampagneDepot>());
        services.AddScoped<ICampagneWriter>(sp => sp.GetRequiredService<CampagneDepot>());
        services.AddScoped<ICampagneAdminReader>(sp => sp.GetRequiredService<CampagneDepot>());

        services.AddScoped<MessageContactDepot>();
        services.AddScoped<IMessageContactReader>(sp => sp.GetRequiredService<MessageContactDepot>());
        services.AddScoped<IMessageContactWriter>(sp => sp.GetRequiredService<MessageContactDepot>());

        services.AddScoped<IEmailSender, EmailNonEnvoye>(); // remplacé par Brevo au module 8

        // Photos : sur le disque de l'API pour l'instant (réglages : section « Photos »).
        services.AddOptions<StockagePhotosOptions>().BindConfiguration(StockagePhotosOptions.Section);
        services.AddSingleton<IStockagePhotos, StockagePhotosLocal>();

        return services;
    }
}