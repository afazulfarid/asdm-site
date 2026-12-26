using Asdm.Application.Actualites;
using Asdm.Application.Campagnes;
using Asdm.Application.Contact;
using Asdm.Application.Projets;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Asdm.Application;

/// <summary>
/// Enregistre les cas d'usage dans l'injection de dépendances.
/// L'API appellera <c>builder.Services.AddApplication()</c> dans Program.cs.
/// </summary>
public static class InjectionDependances
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // L'horloge réelle. « TryAdd » : un test peut avoir enregistré une fausse horloge avant.
        services.TryAddSingleton(TimeProvider.System);

        // Scoped = une instance par requête HTTP (les durées de vie seront détaillées au module 8).
        services.AddScoped<ConsulterProjets>();
        services.AddScoped<CreerProjet>();
        services.AddScoped<ModifierProjet>();
        services.AddScoped<PublierProjet>();
        services.AddScoped<ArchiverProjet>();
        services.AddScoped<AjouterPhotoProjet>();
        services.AddScoped<RetirerPhotoProjet>();

        services.AddScoped<ConsulterActualites>();

        services.AddScoped<ConsulterCampagnes>();
        services.AddScoped<CreerCampagne>();
        services.AddScoped<MettreCampagneEnAvant>();
        services.AddScoped<CloturerCampagne>();
        services.AddScoped<MettreAJourCompteurCampagne>();

        services.AddScoped<EnvoyerMessageContact>();
        services.AddScoped<ConsulterMessages>();
        services.AddScoped<MarquerMessageLu>();
        services.AddScoped<SupprimerMessagesExpires>();

        return services;
    }
}