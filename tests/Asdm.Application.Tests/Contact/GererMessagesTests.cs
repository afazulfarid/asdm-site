using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Contact;
using Asdm.Domain.Contact;

using Microsoft.Extensions.Options;

namespace Asdm.Application.Tests.Contact;

public class GererMessagesTests
{
    private readonly IMessageContactWriter _ecriture = Substitute.For<IMessageContactWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();

    private static MessageContact UnMessageRecuLe(DateTimeOffset date) =>
        MessageContact.Recevoir("Ali", "ali@exemple.fr", SujetContact.Information, "Une question sur vos projets.", date);

    private SupprimerMessagesExpires Suppression(int jours = 365) => new(
        _ecriture, _uniteDeTravail, Options.Create(new ContactOptions { DureeConservationJours = jours }), Donnees.Horloge());

    [Fact]
    public async Task Supprime_les_messages_plus_vieux_que_la_duree_de_conservation()
    {
        MessageContact vieux = UnMessageRecuLe(Donnees.Maintenant.AddDays(-400));
        _ecriture.ListerRecusAvantAsync(Donnees.Maintenant.AddDays(-365), Arg.Any<CancellationToken>()).Returns([vieux]);

        Resultat<int> resultat = await Suppression().ExecuterAsync(CancellationToken.None);

        Assert.Equal(1, resultat.Valeur);
        _ecriture.Received(1).Supprimer(vieux);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sans_message_expire_rien_n_est_enregistre()
    {
        _ecriture.ListerRecusAvantAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns([]);

        Resultat<int> resultat = await Suppression().ExecuterAsync(CancellationToken.None);

        Assert.Equal(0, resultat.Valeur);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }

    [Fact]
    public async Task Une_duree_de_conservation_nulle_est_refusee()
    {
        // Une erreur de configuration ne doit surtout pas effacer tous les messages.
        Resultat<int> resultat = await Suppression(jours: 0).ExecuterAsync(CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        _ecriture.DidNotReceiveWithAnyArgs().Supprimer(default!);
    }

    [Fact]
    public async Task Marquer_comme_lu_utilise_l_heure_de_l_horloge()
    {
        MessageContact message = UnMessageRecuLe(Donnees.Maintenant.AddDays(-1));
        _ecriture.TrouverAsync(message.Id, Arg.Any<CancellationToken>()).Returns(message);

        Resultat resultat = await new MarquerMessageLu(_ecriture, _uniteDeTravail, Donnees.Horloge())
            .ExecuterAsync(message.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Equal(Donnees.Maintenant, message.LuLe);
    }

    [Fact]
    public async Task Supprimer_un_message_l_efface_tout_de_suite()
    {
        MessageContact message = UnMessageRecuLe(Donnees.Maintenant.AddDays(-2));
        _ecriture.TrouverAsync(message.Id, Arg.Any<CancellationToken>()).Returns(message);

        Resultat resultat = await new SupprimerMessage(_ecriture, _uniteDeTravail).ExecuterAsync(message.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        _ecriture.Received(1).Supprimer(message);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Supprimer_un_message_inconnu_repond_introuvable()
    {
        Resultat resultat = await new SupprimerMessage(_ecriture, _uniteDeTravail).ExecuterAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }
}