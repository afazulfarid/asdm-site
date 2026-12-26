using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Application.Tests;

public class InjectionDependancesTests
{
    [Fact]
    public void Tous_les_cas_d_usage_sont_enregistres()
    {
        // Un cas d'usage = une classe publique de la couche Application qui a une méthode publique asynchrone.
        // Si quelqu'un en ajoute un sans l'enregistrer, ce test échoue (au lieu d'une erreur au démarrage de l'API).
        Type[] casUsage = [.. AssemblyReference.Assembly.GetExportedTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Any(m => typeof(Task).IsAssignableFrom(m.ReturnType)))];

        ServiceCollection services = new();
        services.AddApplication();

        Assert.NotEmpty(casUsage);
        Assert.All(casUsage, type => Assert.Contains(services, s => s.ServiceType == type));
    }

    [Fact]
    public void L_horloge_reelle_est_fournie()
    {
        ServiceCollection services = new();
        services.AddApplication();

        Assert.Contains(services, s => s.ServiceType == typeof(TimeProvider));
    }
}