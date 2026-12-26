using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

/// <summary>
/// Accès en écriture aux projets, pour l'espace admin (pattern Repository).
/// On charge l'entité complète, on la modifie avec ses méthodes, puis <c>IUniteDeTravail</c> enregistre.
/// </summary>
public interface IProjetWriter
{
    Task<Projet?> TrouverAsync(Guid id, CancellationToken annulation);

    void Ajouter(Projet projet);

    void Supprimer(Projet projet);
}