using System.Reflection;

namespace Asdm.Api.IntegrationTests;

/// <summary>
/// Vérifie automatiquement le sens des dépendances de la Clean Architecture :
/// Domaine ← Application ← Infrastructure ← Api.
/// Si quelqu'un ajoute par erreur une référence interdite, la CI échoue.
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly Domaine = Asdm.Domain.AssemblyReference.Assembly;
    private static readonly Assembly Application = Asdm.Application.AssemblyReference.Assembly;
    private static readonly Assembly Infrastructure = Asdm.Infrastructure.AssemblyReference.Assembly;

    private static string[] ReferencesAsdm(Assembly assembly) =>
        [.. assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(nom => nom.StartsWith("Asdm.", StringComparison.Ordinal))];

    [Fact]
    public void Le_Domaine_ne_depend_d_aucune_autre_couche()
    {
        Assert.Empty(ReferencesAsdm(Domaine));
    }

    [Fact]
    public void L_Application_ne_depend_que_du_Domaine()
    {
        Assert.All(ReferencesAsdm(Application), nom => Assert.Equal("Asdm.Domain", nom));
    }

    [Fact]
    public void L_Infrastructure_ne_depend_pas_de_l_Api()
    {
        Assert.DoesNotContain("Asdm.Api", ReferencesAsdm(Infrastructure));
    }
}
