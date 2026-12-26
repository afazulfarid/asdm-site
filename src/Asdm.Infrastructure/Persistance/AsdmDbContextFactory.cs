using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// Utilisée uniquement par les outils « dotnet ef » (migrations), jamais par le site.
/// Elle permet de créer les migrations sans démarrer l'API.
/// </summary>
/// <remarks>
/// Base visée : la variable d'environnement <c>ConnectionStrings__Asdm</c> si elle existe,
/// sinon la base locale LocalDB (authentification Windows : aucun mot de passe dans le code).
/// </remarks>
internal sealed class AsdmDbContextFactory : IDesignTimeDbContextFactory<AsdmDbContext>
{
    public AsdmDbContext CreateDbContext(string[] args)
    {
        string chaineConnexion = Environment.GetEnvironmentVariable("ConnectionStrings__Asdm")
            ?? ChainesConnexion.LocalDb;

        DbContextOptions<AsdmDbContext> options = new DbContextOptionsBuilder<AsdmDbContext>()
            .UseSqlServer(chaineConnexion)
            .Options;

        return new AsdmDbContext(options);
    }
}

/// <summary>Chaînes de connexion de développement, sans secret.</summary>
public static class ChainesConnexion
{
    /// <summary>SQL Server LocalDB (installé avec Visual Studio), base « Asdm », connexion avec votre compte Windows.</summary>
    public const string LocalDb = @"Server=(localdb)\MSSQLLocalDB;Database=Asdm;Trusted_Connection=True;TrustServerCertificate=True";
}