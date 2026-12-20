namespace Asdm.Domain.Commun;

/// <summary>
/// Base des contenus que le bureau prépare puis publie (projets, actualités, événements).
/// Les règles de publication sont écrites ici une seule fois pour tous.
/// </summary>
public abstract class ContenuPubliable : Entite
{
    public StatutPublication Statut { get; private set; } = StatutPublication.Brouillon;

    /// <summary>Date de la première publication. Elle ne change plus ensuite, même après une republication.</summary>
    public DateTimeOffset? PublieLe { get; private set; }

    public bool EstVisibleDuPublic => Statut == StatutPublication.Publie;

    /// <param name="maintenant">
    /// L'heure est passée en paramètre plutôt que lue avec DateTimeOffset.Now :
    /// le Domaine ne dépend pas de l'horloge, et les tests choisissent la date qu'ils veulent.
    /// </param>
    public void Publier(DateTimeOffset maintenant)
    {
        if (Statut == StatutPublication.Publie)
        {
            return; // publier deux fois ne change rien
        }

        VerifierAvantPublication();
        Statut = StatutPublication.Publie;
        PublieLe ??= maintenant;
    }

    public void Archiver()
    {
        if (Statut == StatutPublication.Brouillon)
        {
            throw new DomaineException("Un brouillon n'a jamais été publié : supprimez-le plutôt que de l'archiver.");
        }

        Statut = StatutPublication.Archive;
    }

    /// <summary>
    /// Point d'extension : une entité peut ajouter ses propres conditions de publication
    /// (principe ouvert/fermé : on étend sans modifier cette classe).
    /// </summary>
    protected virtual void VerifierAvantPublication()
    {
    }
}