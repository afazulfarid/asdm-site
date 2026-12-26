using Asdm.Application.Actualites;
using Asdm.Application.Campagnes;
using Asdm.Application.Commun;
using Asdm.Application.Contact;
using Asdm.Application.Projets;
using Asdm.Application.TableauDeBord;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Tests.TableauDeBord;

public class ConsulterTableauDeBordTests
{
    private readonly IProjetAdminReader _projets = Substitute.For<IProjetAdminReader>();
    private readonly IActualiteAdminReader _actualites = Substitute.For<IActualiteAdminReader>();
    private readonly ICampagneAdminReader _campagnes = Substitute.For<ICampagneAdminReader>();
    private readonly IMessageContactReader _messages = Substitute.For<IMessageContactReader>();

    public ConsulterTableauDeBordTests()
    {
        _projets.ListerTousAsync(Arg.Any<CancellationToken>()).Returns([]);
        _actualites.ListerToutesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _campagnes.ListerToutesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _messages.ListerAsync(1, ConsulterTableauDeBord.NombreDerniersMessages, Arg.Any<CancellationToken>())
            .Returns(new Page<MessageContactDto>([], 1, ConsulterTableauDeBord.NombreDerniersMessages, 0));
    }

    private Task<TableauDeBordDto> Executer() =>
        new ConsulterTableauDeBord(_projets, _actualites, _campagnes, _messages).ExecuterAsync(CancellationToken.None);

    private static ProjetAdminResume Projet(string titre, StatutPublication statut, int photos) =>
        new(Guid.NewGuid(), titre.ToLowerInvariant(), titre, DomaineProjet.Education, statut, null, photos);

    private static CampagneAdmin Campagne(decimal collecte, bool aLaUne = false, bool cloturee = false) =>
        new(Guid.NewGuid(), TypeCampagne.Don, "Campagne", "Description", new Uri("https://www.helloasso.com/x"),
            null, collecte, 3, null, aLaUne, cloturee);

    [Fact]
    public async Task Compte_les_contenus_en_ligne_et_les_brouillons()
    {
        _projets.ListerTousAsync(Arg.Any<CancellationToken>()).Returns([
            Projet("Puits", StatutPublication.Publie, 2),
            Projet("École", StatutPublication.Publie, 1),
            Projet("Dispensaire", StatutPublication.Brouillon, 0),
            Projet("Ancien", StatutPublication.Archive, 3)]);
        _actualites.ListerToutesAsync(Arg.Any<CancellationToken>()).Returns([
            new ActualiteAdminResume(Guid.NewGuid(), "fete", "Fête", StatutPublication.Brouillon, null)]);
        _messages.CompterNonLusAsync(Arg.Any<CancellationToken>()).Returns(4);

        TableauDeBordDto tableau = await Executer();

        Assert.Equal(2, tableau.ProjetsEnLigne);
        Assert.Equal(1, tableau.ProjetsBrouillons);
        Assert.Equal(0, tableau.ActualitesEnLigne);
        Assert.Equal(1, tableau.ActualitesBrouillons);
        Assert.Equal(4, tableau.MessagesNonLus);
    }

    [Fact]
    public async Task Les_campagnes_cloturees_ne_comptent_pas_dans_le_montant_en_cours()
    {
        _campagnes.ListerToutesAsync(Arg.Any<CancellationToken>()).Returns([
            Campagne(150m, aLaUne: true), Campagne(50m), Campagne(1_000m, cloturee: true)]);

        TableauDeBordDto tableau = await Executer();

        Assert.Equal(2, tableau.CampagnesEnCours);
        Assert.Equal(200m, tableau.MontantCollecteEnCours);
        Assert.Empty(tableau.ATraiter);
    }

    [Fact]
    public async Task Liste_ce_qui_est_a_traiter_du_plus_urgent_au_moins_urgent()
    {
        ProjetAdminResume sansPhoto = Projet("Puits", StatutPublication.Publie, 0);
        ProjetAdminResume brouillon = Projet("École", StatutPublication.Brouillon, 1);
        _projets.ListerTousAsync(Arg.Any<CancellationToken>()).Returns([brouillon, sansPhoto]);
        _campagnes.ListerToutesAsync(Arg.Any<CancellationToken>()).Returns([Campagne(10m)]); // en cours, pas à la une

        TableauDeBordDto tableau = await Executer();

        Assert.Equal(
            [TypeATraiter.ProjetEnLigneSansPhoto, TypeATraiter.AucuneCampagneALaUne, TypeATraiter.ProjetBrouillon],
            tableau.ATraiter.Select(p => p.Type));
        Assert.Equal(sansPhoto.Id, tableau.ATraiter[0].Id);
        Assert.Equal("École", tableau.ATraiter[2].Titre);
    }

    [Fact]
    public async Task Sans_campagne_en_cours_l_absence_de_une_n_est_pas_signalee()
    {
        _campagnes.ListerToutesAsync(Arg.Any<CancellationToken>()).Returns([Campagne(10m, cloturee: true)]);

        TableauDeBordDto tableau = await Executer();

        Assert.DoesNotContain(tableau.ATraiter, p => p.Type == TypeATraiter.AucuneCampagneALaUne);
    }
}