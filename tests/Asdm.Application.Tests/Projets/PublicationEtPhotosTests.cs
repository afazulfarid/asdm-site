using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Tests.Projets;

public class PublicationEtPhotosTests
{
    private readonly IProjetWriter _ecriture = Substitute.For<IProjetWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();

    private Projet Existant(Projet projet)
    {
        _ecriture.TrouverAsync(projet.Id, Arg.Any<CancellationToken>()).Returns(projet);
        return projet;
    }

    [Fact]
    public async Task Publier_utilise_l_heure_de_l_horloge()
    {
        Projet projet = Existant(Donnees.UnProjetAvecPhoto());

        Resultat resultat = await new PublierProjet(_ecriture, _uniteDeTravail, Donnees.Horloge())
            .ExecuterAsync(projet.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Equal(Donnees.Maintenant, projet.PublieLe);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publier_sans_photo_renvoie_la_regle_du_Domaine()
    {
        Projet projet = Existant(Donnees.UnProjet());

        Resultat resultat = await new PublierProjet(_ecriture, _uniteDeTravail, Donnees.Horloge())
            .ExecuterAsync(projet.Id, CancellationToken.None);

        Assert.Equal(Erreur.Validation("Ajoutez au moins une photo avant de publier le projet."), resultat.Erreur);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }

    [Fact]
    public async Task Archiver_un_projet_publie()
    {
        Projet projet = Existant(Donnees.UnProjetAvecPhoto());
        projet.Publier(Donnees.Maintenant);

        Resultat resultat = await new ArchiverProjet(_ecriture, _uniteDeTravail).ExecuterAsync(projet.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Equal(StatutPublication.Archive, projet.Statut);
    }

    [Fact]
    public async Task Ajouter_une_photo_renvoie_son_identifiant()
    {
        Projet projet = Existant(Donnees.UnProjet());

        Resultat<Guid> resultat = await new AjouterPhotoProjet(_ecriture, _uniteDeTravail).ExecuterAsync(
            new AjouterPhotoCommande(projet.Id, Donnees.UnePhoto, "Le chantier"), CancellationToken.None);

        Assert.Equal(projet.Photos.Single().Id, resultat.Valeur);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Ajouter_une_photo_sans_description_est_refuse()
    {
        Projet projet = Existant(Donnees.UnProjet());

        Resultat<Guid> resultat = await new AjouterPhotoProjet(_ecriture, _uniteDeTravail).ExecuterAsync(
            new AjouterPhotoCommande(projet.Id, Donnees.UnePhoto, ""), CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        Assert.Empty(projet.Photos);
    }

    [Fact]
    public async Task Retirer_une_photo()
    {
        Projet projet = Existant(Donnees.UnProjetAvecPhoto());

        Resultat resultat = await new RetirerPhotoProjet(_ecriture, _uniteDeTravail)
            .ExecuterAsync(projet.Id, projet.Photos[0].Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Empty(projet.Photos);
    }
}