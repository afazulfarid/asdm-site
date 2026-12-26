using Microsoft.AspNetCore.Identity;

namespace Asdm.Api.Authentification;

/// <summary>Les messages d'erreur d'Identity en français (ils sont en anglais par défaut).</summary>
internal sealed class MessagesIdentite : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        Erreur(nameof(DefaultError), "Une erreur inattendue s'est produite.");

    public override IdentityError PasswordMismatch() =>
        Erreur(nameof(PasswordMismatch), "Le mot de passe actuel est incorrect.");

    public override IdentityError PasswordTooShort(int length) =>
        Erreur(nameof(PasswordTooShort), $"Le mot de passe doit contenir au moins {length} caractères.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Erreur(nameof(PasswordRequiresUniqueChars), $"Le mot de passe doit contenir au moins {uniqueChars} caractères différents.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Erreur(nameof(PasswordRequiresNonAlphanumeric), "Le mot de passe doit contenir un caractère spécial.");

    public override IdentityError PasswordRequiresDigit() =>
        Erreur(nameof(PasswordRequiresDigit), "Le mot de passe doit contenir un chiffre.");

    public override IdentityError PasswordRequiresLower() =>
        Erreur(nameof(PasswordRequiresLower), "Le mot de passe doit contenir une minuscule.");

    public override IdentityError PasswordRequiresUpper() =>
        Erreur(nameof(PasswordRequiresUpper), "Le mot de passe doit contenir une majuscule.");

    public override IdentityError InvalidEmail(string? email) =>
        Erreur(nameof(InvalidEmail), $"L'adresse e-mail « {email} » n'est pas valide.");

    public override IdentityError InvalidUserName(string? userName) =>
        Erreur(nameof(InvalidUserName), $"L'identifiant « {userName} » n'est pas valide.");

    public override IdentityError DuplicateEmail(string email) =>
        Erreur(nameof(DuplicateEmail), $"Un compte existe déjà avec l'adresse « {email} ».");

    public override IdentityError DuplicateUserName(string userName) =>
        Erreur(nameof(DuplicateUserName), $"Un compte existe déjà avec l'identifiant « {userName} ».");

    private static IdentityError Erreur(string code, string description) => new() { Code = code, Description = description };
}