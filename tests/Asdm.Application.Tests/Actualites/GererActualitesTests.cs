using Asdm.Application.Abstractions;
using Asdm.Application.Actualites;
using Asdm.Application.Commun;
using Asdm.Domain.Actualites;
using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Application.Tests.Actualites;

public class GererActualitesTests
{
    private readonly IActualiteAdminReader _lecture = Substitute.For<IActualiteAdminReader>();
    private readonly IActualiteWriter _ecriture = Substitute.For<IActualiteWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();

    private Actualite Existante(Actualite actualite)
    {
        _ecriture.TrouverAsync(actualite.Id, Arg.Any<CancellationToken>()).Returns(actualite);
        return actualite;
    }

    [Fact]
    public async Task Creer_une_actualite_l_enregistre_en_brouillon()
    {
        Resultat<Guid> resultat = await new CreerActualite(_lecture, _ecriture, _uniteDeTravail)
            .ExecuterAsync(new EcrireActualiteCommande("Le puits est fini", "Bonne nouvelle."), CancellationToken.None);

        Assert.True(resultat.EstReussi);
        _ecriture.Received(1).Ajouter(Arg.Is<Actualite>(a => a.Statut == StatutPublication.Brouillon && a.Id == resultat.Valeur));
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deux_actualites_ne_peuvent_pas_avoir_la_meme_adresse()
    {
        _lecture.SlugExisteAsync(Arg.Any<Slug>(), null, Arg.Any<CancellationToken>()).Returns(true);

        Resultat<Guid> resultat = await new CreerActualite(_lecture, _ecriture, _uniteDeTravail)
            .ExecuterAsync(new EcrireActualiteCommande("Le puits est fini", "Texte."), CancellationToken.None);

        Assert.Equal(TypeErreur.Conflit, resultat.Erreur?.Type);
        _ecriture.DidNotReceiveWithAnyArgs().Ajouter(default!);
    }

    [Fact]
    public async Task Un_titre_vide_est_refuse()
    {
        Resultat<Guid> resultat = await new CreerActualite(_lecture, _ecriture, _uniteDeTravail)
            .ExecuterAsync(new EcrireActualiteCommande("", "Texte."), CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
    }

    [Fact]
    public async Task Modifier_une_actualite_enregistre_le_nouveau_texte()
    {
        Actualite actualite = Existante(Actualite.Creer("Titre", "Ancien texte."));

        Resultat resultat = await new ModifierActualite(_lecture, _ecriture, _uniteDeTravail)
            .ExecuterAsync(actualite.Id, new EcrireActualiteCommande("Titre", "Nouveau texte."), CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Equal("Nouveau texte.", actualite.Contenu);
    }

    [Fact]
    public async Task Publier_date_l_actualite_avec_l_horloge()
    {
        Actualite actualite = Existante(Actualite.Creer("Titre", "Texte."));

        Resultat resultat = await new PublierActualite(_ecriture, _uniteDeTravail, Donnees.Horloge())
            .PublierAsync(actualite.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Equal(Donnees.Maintenant, actualite.PublieLe);
    }

    [Fact]
    public async Task Une_actualite_publiee_s_archive_mais_ne_se_supprime_pas()
    {
        Actualite actualite = Existante(Actualite.Creer("Titre", "Texte."));
        actualite.Publier(Donnees.Maintenant);
        PublierActualite cas = new(_ecriture, _uniteDeTravail, Donnees.Horloge());

        Resultat suppression = await cas.SupprimerAsync(actualite.Id, CancellationToken.None);
        Resultat archivage = await cas.ArchiverAsync(actualite.Id, CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, suppression.Erreur?.Type);
        Assert.True(archivage.EstReussi);
        Assert.Equal(StatutPublication.Archive, actualite.Statut);
        _ecriture.DidNotReceiveWithAnyArgs().Supprimer(default!);
    }

    [Fact]
    public async Task Un_brouillon_se_supprime()
    {
        Actualite brouillon = Existante(Actualite.Creer("Titre", "Texte."));

        Resultat resultat = await new PublierActualite(_ecriture, _uniteDeTravail, Donnees.Horloge())
            .SupprimerAsync(brouillon.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        _ecriture.Received(1).Supprimer(brouillon);
    }
}