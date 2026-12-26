using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Projets;

namespace Asdm.Application.Tests.Projets;

public class PhotosProjetTests
{
    private static readonly Uri AdresseStockee = new("https://images.exemple.fr/stockee.jpg");

    private readonly IProjetWriter _ecriture = Substitute.For<IProjetWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();
    private readonly IStockagePhotos _stockage = Substitute.For<IStockagePhotos>();

    public PhotosProjetTests() =>
        _stockage.EnregistrerAsync(default, default, default).ReturnsForAnyArgs(AdresseStockee);

    private Projet Existant(Projet projet)
    {
        _ecriture.TrouverAsync(projet.Id, Arg.Any<CancellationToken>()).Returns(projet);
        return projet;
    }

    private AjouterPhotoProjet Ajout() => new(_ecriture, _uniteDeTravail, _stockage);

    /// <summary>Le début d'un vrai fichier JPEG (sa signature), suivi d'octets quelconques.</summary>
    internal static byte[] UnJpeg() => [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[100]];

    [Fact]
    public async Task Une_photo_jpeg_est_stockee_puis_ajoutee_au_projet()
    {
        Projet projet = Existant(Donnees.UnProjet());

        Resultat<Guid> resultat = await Ajout().ExecuterAsync(new AjouterPhotoCommande(projet.Id, UnJpeg(), "Le chantier"), CancellationToken.None);

        Photo photo = Assert.Single(projet.Photos);
        Assert.Equal(photo.Id, resultat.Valeur);
        Assert.Equal(AdresseStockee, photo.Url);
        await _stockage.Received(1).EnregistrerAsync(Arg.Any<ReadOnlyMemory<byte>>(), FormatImage.Jpeg, Arg.Any<CancellationToken>());
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_une_image_est_refuse_sans_rien_stocker()
    {
        Projet projet = Existant(Donnees.UnProjet());
        byte[] faux = "MZ... un programme renommé en .jpg"u8.ToArray();

        Resultat<Guid> resultat = await Ajout().ExecuterAsync(new AjouterPhotoCommande(projet.Id, faux, "Photo"), CancellationToken.None);

        Assert.Equal("Ce fichier n'est pas une photo JPEG, PNG ou WebP.", resultat.Erreur?.Message);
        await _stockage.DidNotReceiveWithAnyArgs().EnregistrerAsync(default, default, default);
    }

    [Fact]
    public async Task Si_le_domaine_refuse_la_photo_le_fichier_stocke_est_supprime()
    {
        Projet projet = Existant(Donnees.UnProjet());

        Resultat<Guid> resultat = await Ajout().ExecuterAsync(new AjouterPhotoCommande(projet.Id, UnJpeg(), ""), CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type); // description obligatoire
        Assert.Empty(projet.Photos);
        await _stockage.Received(1).SupprimerAsync(AdresseStockee, Arg.Any<CancellationToken>());
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }

    [Fact]
    public async Task Si_la_base_echoue_le_fichier_stocke_est_supprime()
    {
        Projet projet = Existant(Donnees.UnProjet());
        _uniteDeTravail.EnregistrerAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new TimeoutException()));

        await Assert.ThrowsAsync<TimeoutException>(() =>
            Ajout().ExecuterAsync(new AjouterPhotoCommande(projet.Id, UnJpeg(), "Photo"), CancellationToken.None));

        await _stockage.Received(1).SupprimerAsync(AdresseStockee, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Retirer_une_photo_supprime_aussi_son_fichier()
    {
        Projet projet = Existant(Donnees.UnProjetAvecPhoto());
        Uri adresse = projet.Photos[0].Url;

        Resultat resultat = await new RetirerPhotoProjet(_ecriture, _uniteDeTravail, _stockage)
            .ExecuterAsync(projet.Id, projet.Photos[0].Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Empty(projet.Photos);
        await _stockage.Received(1).SupprimerAsync(adresse, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deplacer_une_photo_change_la_photo_principale()
    {
        Projet projet = Existant(Donnees.UnProjetAvecPhoto());
        Photo deuxieme = projet.AjouterPhoto(new Uri("https://images.exemple.fr/2.jpg"), "Deuxième");

        Resultat resultat = await new DeplacerPhotoProjet(_ecriture, _uniteDeTravail)
            .ExecuterAsync(projet.Id, deuxieme.Id, 0, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.Same(deuxieme, projet.Photos[0]);
    }

    [Fact]
    public async Task Seul_un_brouillon_peut_etre_supprime_et_ses_photos_partent_avec_lui()
    {
        Projet brouillon = Existant(Donnees.UnProjetAvecPhoto());
        Projet publie = Existant(Donnees.UnProjetAvecPhoto());
        publie.Publier(Donnees.Maintenant);
        SupprimerProjet suppression = new(_ecriture, _uniteDeTravail, _stockage);

        Resultat refus = await suppression.ExecuterAsync(publie.Id, CancellationToken.None);
        Resultat succes = await suppression.ExecuterAsync(brouillon.Id, CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, refus.Erreur?.Type);
        Assert.True(succes.EstReussi);
        _ecriture.Received(1).Supprimer(brouillon);
        await _stockage.Received(1).SupprimerAsync(Donnees.UnePhoto, Arg.Any<CancellationToken>());
    }
}

public class VerificationImageTests
{
    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0 }, "Jpeg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0 }, "Png")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 }, "Webp")]
    public void Reconnait_les_formats_acceptes_a_leur_signature(byte[] debut, string attendu)
    {
        Assert.Equal(attendu, VerificationImage.Verifier(debut).Valeur.ToString());
    }

    [Fact]
    public void Refuse_un_fichier_vide_ou_trop_gros()
    {
        Assert.Equal("Le fichier est vide.", VerificationImage.Verifier([]).Erreur?.Message);
        Assert.StartsWith("La photo dépasse 5 Mo", VerificationImage.Verifier(new byte[VerificationImage.TailleMax + 1]).Erreur?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuse_un_gif_ou_un_svg()
    {
        Assert.False(VerificationImage.Verifier("GIF89a"u8).EstReussi);
        Assert.False(VerificationImage.Verifier("<svg xmlns=\"http://www.w3.org/2000/svg\">"u8).EstReussi);
    }
}