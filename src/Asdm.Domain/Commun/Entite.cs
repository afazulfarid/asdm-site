namespace Asdm.Domain.Commun;

/// <summary>
/// Classe de base de toutes les entités : un objet qui a une identité propre et qui dure dans le temps.
/// Deux entités sont « la même » si elles ont le même identifiant, même si leurs autres valeurs diffèrent
/// (un projet dont on corrige le titre reste le même projet).
/// </summary>
public abstract class Entite : IEquatable<Entite>
{
    /// <summary>
    /// Crée une entité avec un nouvel identifiant.
    /// Guid version 7 : unique, généré sans base de données, et croissant dans le temps,
    /// ce qui garde les index SQL Server efficaces.
    /// </summary>
    protected Entite()
        : this(Guid.CreateVersion7())
    {
    }

    protected Entite(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomaineException("L'identifiant ne peut pas être vide.");
        }

        Id = id;
    }

    /// <remarks><c>private init</c> : fixé à la création, jamais modifiable ensuite ; EF Core peut le renseigner en relisant la base.</remarks>
    public Guid Id { get; private init; }

    public bool Equals(Entite? other) =>
        other is not null && other.GetType() == GetType() && other.Id == Id;

    public override bool Equals(object? obj) => Equals(obj as Entite);

    public override int GetHashCode() => Id.GetHashCode();
}