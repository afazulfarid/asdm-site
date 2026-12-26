using Asdm.Domain.Commun;

namespace Asdm.Application.Commun;

/// <summary>Les sortes d'échec prévus. L'API les traduira en codes HTTP (module 6).</summary>
public enum TypeErreur
{
    /// <summary>Donnée refusée par une règle (titre vide, lien non HelloAsso…) → 400.</summary>
    Validation,

    /// <summary>L'élément demandé n'existe pas → 404.</summary>
    Introuvable,

    /// <summary>L'action entre en conflit avec un autre élément (adresse déjà prise…) → 409.</summary>
    Conflit,
}

/// <summary>Un échec prévu, avec un message montrable tel quel à l'utilisateur.</summary>
public sealed record Erreur(TypeErreur Type, string Message)
{
    public static Erreur Validation(string message) => new(TypeErreur.Validation, message);

    public static Erreur Introuvable(string message) => new(TypeErreur.Introuvable, message);

    public static Erreur Conflit(string message) => new(TypeErreur.Conflit, message);
}

/// <summary>
/// Ce que renvoie un cas d'usage : un succès, ou une <see cref="Erreur"/>.
/// </summary>
/// <remarks>
/// Pourquoi pas des exceptions partout ? Un titre vide ou un projet introuvable ne sont pas des
/// situations exceptionnelles : ce sont des issues normales qu'on veut voir dans la signature de la méthode.
/// Les exceptions restent pour les vraies pannes (base de données injoignable…).
/// </remarks>
public class Resultat
{
    protected Resultat(Erreur? erreur) => Erreur = erreur;

    public Erreur? Erreur { get; }

    public bool EstReussi => Erreur is null;

    public static Resultat Succes() => new(null);

    public static Resultat Echec(Erreur erreur) => new(erreur);

    public static Resultat<T> Succes<T>(T valeur) => new(valeur, null);

    public static Resultat<T> Echec<T>(Erreur erreur) => new(default, erreur);

    /// <summary>
    /// Exécute du code du Domaine et transforme une règle non respectée (<see cref="DomaineException"/>)
    /// en erreur de validation. Les cas d'usage n'ont ainsi pas de try/catch à répéter.
    /// </summary>
    public static Resultat Capturer(Action action)
    {
        try
        {
            action();
            return Succes();
        }
        catch (DomaineException e)
        {
            return Echec(Erreur.Validation(e.Message));
        }
    }

    /// <inheritdoc cref="Capturer(Action)"/>
    public static Resultat<T> Capturer<T>(Func<T> fonction)
    {
        try
        {
            return Succes(fonction());
        }
        catch (DomaineException e)
        {
            return Echec<T>(Erreur.Validation(e.Message));
        }
    }
}

/// <summary>Un résultat qui porte une valeur en cas de succès (l'identifiant créé, une page de projets…).</summary>
public sealed class Resultat<T> : Resultat
{
    internal Resultat(T? valeur, Erreur? erreur)
        : base(erreur) => Valeur = valeur;

    /// <summary>Renseignée seulement si <see cref="Resultat.EstReussi"/>.</summary>
    public T? Valeur { get; }
}