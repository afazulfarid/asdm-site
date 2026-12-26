using Asdm.Domain.Campagnes;
using Asdm.Domain.Projets;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Asdm.Application.Tests;

/// <summary>Objets prêts à l'emploi pour les tests : chaque test ne précise que ce qui compte pour lui.</summary>
internal static class Donnees
{
    public static readonly DateTimeOffset Maintenant = new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);

    public static readonly Uri UnePhoto = new("https://images.exemple.fr/puits.jpg");

    public const string LienHelloAsso = "https://www.helloasso.com/associations/asdm/formulaires/1";

    /// <summary>Un vrai cache mémoire, neuf et vide pour chaque test.</summary>
    public static HybridCache CacheVide() =>
        new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>();

    /// <summary>Une horloge arrêtée à <see cref="Maintenant"/> : le test choisit l'heure.</summary>
    public static FakeTimeProvider Horloge() => new(Maintenant);

    public static Projet UnProjet(string titre = "Puits d'eau à Fomboni") =>
        Projet.Creer(titre, "Un puits pour le quartier.", "Description complète.", DomaineProjet.EauEtAssainissement);

    public static Projet UnProjetAvecPhoto()
    {
        Projet projet = UnProjet();
        projet.AjouterPhoto(UnePhoto, "Le puits terminé");
        return projet;
    }

    public static Campagne UneCampagne(string nom = "Fonds de solidarité") =>
        Campagne.Creer(TypeCampagne.Don, nom, "Pour les projets à Fomboni.", LienHelloAsso, 5000);
}