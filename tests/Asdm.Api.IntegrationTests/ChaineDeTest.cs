using Microsoft.Data.SqlClient;

namespace Asdm.Api.IntegrationTests;

/// <summary>Fabrique la chaîne de connexion d'une base de test NEUVE, au nom unique.</summary>
/// <remarks>
/// Les séries de tests tournent en parallèle et suppriment leur base à la fin : chacune a donc la sienne,
/// sinon l'une effacerait la base d'une autre en plein travail.
/// Par défaut, le serveur est LocalDB ; la variable d'environnement <c>ASDM_TESTS_SQL</c> permet d'en viser un autre
/// (on y met le serveur et l'authentification, sans nom de base).
/// </remarks>
internal static class ChaineDeTest
{
    public static string Nouvelle()
    {
        SqlConnectionStringBuilder chaine = new(
            Environment.GetEnvironmentVariable("ASDM_TESTS_SQL")
            ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True")
        {
            InitialCatalog = $"Asdm_Tests_{Guid.NewGuid():N}",
        };

        return chaine.ConnectionString;
    }
}