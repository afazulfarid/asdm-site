using System.Net.Http.Json;

using Asdm.Application.Abstractions;

using Microsoft.Extensions.Options;

namespace Asdm.Infrastructure.Courriel;

/// <summary>
/// Envoie les e-mails par l'API de Brevo (service d'e-mails français, offre gratuite de 300 e-mails par jour).
/// </summary>
/// <remarks>
/// <para>
/// C'est un « client HTTP typé » : on ne crée jamais <c>new HttpClient()</c> soi-même. L'usine
/// (<c>AddHttpClient&lt;EmailBrevo&gt;</c>) fournit un HttpClient déjà réglé (adresse, clé, délai) et recycle
/// les connexions réseau en coulisses. Un <c>new HttpClient()</c> à chaque e-mail finirait par épuiser les ports.
/// </para>
/// <para>
/// Substitution de Liskov (le L de SOLID) : cette classe, <see cref="EmailNonEnvoye"/> et la doublure des tests
/// respectent le même contrat <see cref="IEmailSender"/>. Le cas d'usage ne voit pas la différence.
/// </para>
/// </remarks>
internal sealed class EmailBrevo(HttpClient http, IOptions<BrevoOptions> options) : IEmailSender
{
    public async Task EnvoyerAsync(EmailSortant email, CancellationToken annulation)
    {
        BrevoOptions reglages = options.Value;

        // Le format attendu par Brevo : https://developers.brevo.com/reference/sendtransacemail
        var corps = new
        {
            sender = new { name = reglages.NomExpediteur, email = reglages.EmailExpediteur },
            to = new[] { new { email = email.Destinataire } },
            replyTo = email.RepondreA is null ? null : new { email = email.RepondreA },
            subject = email.Sujet,
            textContent = email.Corps,
        };

        using HttpResponseMessage reponse = await http.PostAsJsonAsync("smtp/email", corps, annulation);

        // Un refus de Brevo (clé invalide, expéditeur non validé, quota atteint) devient une exception.
        // Le cas d'usage la rattrape : le message reste enregistré et visible dans l'espace admin.
        // On ne recopie pas la réponse de Brevo dans l'exception : elle pourrait citer l'adresse du destinataire.
        reponse.EnsureSuccessStatusCode();
    }
}