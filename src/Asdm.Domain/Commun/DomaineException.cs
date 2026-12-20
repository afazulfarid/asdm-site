namespace Asdm.Domain.Commun;

/// <summary>
/// Levée quand une règle métier n'est pas respectée (titre vide, lien qui n'est pas HelloAsso…).
/// Le message est écrit pour être montré tel quel au bureau dans l'espace admin.
/// </summary>
public sealed class DomaineException : Exception
{
    public DomaineException()
    {
    }

    public DomaineException(string message)
        : base(message)
    {
    }

    public DomaineException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}