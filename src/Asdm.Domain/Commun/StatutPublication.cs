namespace Asdm.Domain.Commun;

/// <summary>Où en est un contenu : en préparation, visible du public, ou retiré.</summary>
public enum StatutPublication
{
    /// <summary>En préparation : seul le bureau le voit (aperçu avant publication).</summary>
    Brouillon,

    /// <summary>Visible sur le site public.</summary>
    Publie,

    /// <summary>Retiré du site, mais conservé (on peut le republier).</summary>
    Archive,
}