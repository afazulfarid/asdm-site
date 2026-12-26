using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Projets;
using Asdm.Domain.Valeurs;

namespace Asdm.Application.Tests.Projets;

public class CreerProjetTests
{
    // Les doublures : de fausses implémentations des interfaces, créées par NSubstitute.
    // Pas de base de données : le test ne vérifie QUE la logique du cas d'usage.
    private readonly IProjetReader _lecture = Substitute.For<IProjetReader>();
    private readonly IProjetWriter _ecriture = Substitute.For<IProjetWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();

    private CreerProjet CasUsage() => new(_lecture, _ecriture, _uniteDeTravail);

    private static CreerProjetCommande Commande(string? titre = "Puits d'eau à Fomboni") =>
        new(titre, "Un puits pour le quartier.", "Description.", DomaineProjet.EauEtAssainissement);

    [Fact]
    public async Task Cree_le_projet_et_l_enregistre()
    {
        Resultat<Guid> resultat = await CasUsage().ExecuterAsync(Commande(), CancellationToken.None);

        Assert.True(resultat.EstReussi);
        _ecriture.Received(1).Ajouter(Arg.Is<Projet>(p => p.Id == resultat.Valeur && p.Titre == "Puits d'eau à Fomboni"));
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Renvoie_l_erreur_du_Domaine_sans_rien_enregistrer()
    {
        Resultat<Guid> resultat = await CasUsage().ExecuterAsync(Commande(titre: ""), CancellationToken.None);

        Assert.Equal(Erreur.Validation("Le titre est obligatoire."), resultat.Erreur);
        _ecriture.DidNotReceiveWithAnyArgs().Ajouter(default!);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }

    [Fact]
    public async Task Refuse_une_adresse_deja_utilisee()
    {
        _lecture.SlugExisteAsync(Arg.Is<Slug>(s => s.Valeur == "puits-d-eau-a-fomboni"), null, Arg.Any<CancellationToken>())
            .Returns(true);

        Resultat<Guid> resultat = await CasUsage().ExecuterAsync(Commande(), CancellationToken.None);

        Assert.Equal(TypeErreur.Conflit, resultat.Erreur?.Type);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }
}