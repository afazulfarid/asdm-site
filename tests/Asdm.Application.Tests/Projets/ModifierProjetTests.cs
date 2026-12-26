using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Projets;
using Asdm.Domain.Valeurs;

namespace Asdm.Application.Tests.Projets;

public class ModifierProjetTests
{
    private readonly IProjetReader _lecture = Substitute.For<IProjetReader>();
    private readonly IProjetWriter _ecriture = Substitute.For<IProjetWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();

    private ModifierProjet CasUsage() => new(_lecture, _ecriture, _uniteDeTravail);

    private Projet ProjetExistant()
    {
        Projet projet = Donnees.UnProjet();
        _ecriture.TrouverAsync(projet.Id, Arg.Any<CancellationToken>()).Returns(projet);
        return projet;
    }

    [Fact]
    public async Task Modifie_et_enregistre()
    {
        Projet projet = ProjetExistant();

        Resultat resultat = await CasUsage().ExecuterAsync(
            new ModifierProjetCommande(projet.Id, "École de Fomboni", "Résumé", "Description", DomaineProjet.Education),
            CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Equal("École de Fomboni", projet.Titre);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Un_projet_inconnu_est_introuvable()
    {
        Resultat resultat = await CasUsage().ExecuterAsync(
            new ModifierProjetCommande(Guid.NewGuid(), "Titre", "Résumé", "Description", DomaineProjet.Sante),
            CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
    }

    [Fact]
    public async Task Verifie_l_adresse_en_excluant_le_projet_lui_meme()
    {
        Projet projet = ProjetExistant();
        _lecture.SlugExisteAsync(Arg.Any<Slug>(), projet.Id, Arg.Any<CancellationToken>()).Returns(true);

        Resultat resultat = await CasUsage().ExecuterAsync(
            new ModifierProjetCommande(projet.Id, "Titre pris", "Résumé", "Description", DomaineProjet.Sante),
            CancellationToken.None);

        Assert.Equal(TypeErreur.Conflit, resultat.Erreur?.Type);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }
}