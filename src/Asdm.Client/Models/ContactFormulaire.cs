using System.ComponentModel.DataAnnotations;

namespace Asdm.Client.Models;

/// <summary>
/// Données saisies dans le formulaire de contact.
/// RGPD : on ne demande que le strict nécessaire (nom, e-mail, message).
/// Les attributs de validation affichent des messages clairs en français.
/// </summary>
/// <remarks>
/// Cette validation dans le navigateur sert le CONFORT du visiteur (erreur affichée tout de suite).
/// Elle ne protège rien : un robot appelle l'API directement. La vraie validation est faite par l'API (Domaine).
/// </remarks>
public sealed class ContactFormulaire
{
    [Required(ErrorMessage = "Indiquez votre nom.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser 100 caractères.")]
    public string Nom { get; set; } = "";

    [Required(ErrorMessage = "Indiquez votre adresse e-mail.")]
    [EmailAddress(ErrorMessage = "Cette adresse e-mail n'est pas valide (exemple : prenom.nom@exemple.fr).")]
    [StringLength(254)]
    public string Email { get; set; } = "";

    public SujetContact Sujet { get; set; } = SujetContact.Information;

    [Required(ErrorMessage = "Écrivez votre message.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Votre message doit faire entre 10 et 4 000 caractères.")]
    public string Message { get; set; } = "";

    // Case d'information non pré-cochée (exigence RGPD du plan). Elle n'est pas envoyée à l'API.
    [Range(typeof(bool), "true", "true", ErrorMessage = "Cochez la case pour confirmer que vous avez lu l'information.")]
    public bool InformationLue { get; set; }

    /// <summary>Champ piège à robots : invisible pour les visiteurs, il doit rester vide.</summary>
    public string SiteWeb { get; set; } = "";
}