using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Contact;
using Asdm.Domain.Contact;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Asdm.Application.Tests.Contact;

public class EnvoyerMessageContactTests
{
    private readonly IMessageContactWriter _ecriture = Substitute.For<IMessageContactWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();
    private readonly IEmailSender _emails = Substitute.For<IEmailSender>();

    private EnvoyerMessageContact CasUsage() => new(
        _ecriture,
        _uniteDeTravail,
        _emails,
        Options.Create(new ContactOptions { EmailBureau = "bureau@asdm-monimoimdji.fr" }),
        Donnees.Horloge(),
        NullLogger<EnvoyerMessageContact>.Instance);

    private static EnvoyerMessageCommande Commande(string? email = "fatima@exemple.fr") =>
        new("Fatima", email, SujetContact.Partenariat, "Bonjour, notre entreprise souhaite vous aider.");

    [Fact]
    public async Task Enregistre_puis_previent_le_bureau()
    {
        Resultat resultat = await CasUsage().ExecuterAsync(Commande(), CancellationToken.None);

        Assert.True(resultat.EstReussi);
        // Received.InOrder vérifie l'ORDRE : enregistrer d'abord, envoyer l'e-mail ensuite.
        Received.InOrder(() =>
        {
            _ecriture.Ajouter(Arg.Is<MessageContact>(m => m.Nom == "Fatima" && m.RecuLe == Donnees.Maintenant));
            _uniteDeTravail.EnregistrerAsync(Arg.Any<CancellationToken>());
            _emails.EnvoyerAsync(
                Arg.Is<EmailSortant>(e =>
                    e.Destinataire == "bureau@asdm-monimoimdji.fr"
                    && e.RepondreA == "fatima@exemple.fr"
                    && e.Sujet.Contains("Partenariat", StringComparison.Ordinal)),
                Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Une_saisie_invalide_n_enregistre_rien_et_n_envoie_rien()
    {
        Resultat resultat = await CasUsage().ExecuterAsync(Commande(email: "pas-un-email"), CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        _ecriture.DidNotReceiveWithAnyArgs().Ajouter(default!);
        await _emails.DidNotReceiveWithAnyArgs().EnvoyerAsync(default!, default);
    }

    [Fact]
    public async Task Si_l_email_echoue_le_message_reste_enregistre_et_le_visiteur_voit_un_succes()
    {
        _emails.EnvoyerAsync(Arg.Any<EmailSortant>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new HttpRequestException("Service d'e-mails indisponible")));

        Resultat resultat = await CasUsage().ExecuterAsync(Commande(), CancellationToken.None);

        Assert.True(resultat.EstReussi);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Une_annulation_n_est_pas_avalee()
    {
        // Le visiteur a fermé la page : on arrête vraiment, sans faire semblant d'avoir réussi.
        _emails.EnvoyerAsync(Arg.Any<EmailSortant>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new OperationCanceledException()));

        await Assert.ThrowsAsync<OperationCanceledException>(() => CasUsage().ExecuterAsync(Commande(), CancellationToken.None));
    }
}