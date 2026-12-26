using Asdm.Domain.Commun;
using Asdm.Domain.Evenements;

namespace Asdm.Domain.Tests.Evenements;

public class EvenementTests
{
    private static readonly DateTimeOffset Debut = new(2027, 6, 12, 19, 0, 0, TimeSpan.FromHours(2));

    private static Evenement UnEvenement(DateTimeOffset? fin = null, string? lien = null) =>
        Evenement.Creer("Soirée culturelle comorienne", Debut, fin, "Neuilly-sur-Marne", "10 €", "Musique et cuisine.", lien);

    [Fact]
    public void Se_cree_sans_lien_d_inscription_pour_un_evenement_gratuit()
    {
        Evenement evenement = UnEvenement();

        Assert.Null(evenement.LienInscription);
        Assert.Equal(StatutPublication.Brouillon, evenement.Statut);
    }

    [Fact]
    public void Accepte_une_billetterie_helloasso()
    {
        Evenement evenement = UnEvenement(lien: "https://www.helloasso.com/associations/asdm/evenements/soiree");
        Assert.NotNull(evenement.LienInscription);
    }

    [Fact]
    public void Refuse_une_billetterie_hors_helloasso()
    {
        Assert.Throws<DomaineException>(() => UnEvenement(lien: "https://www.billetterie-pirate.fr/soiree"));
    }

    [Fact]
    public void Refuse_une_fin_avant_le_debut()
    {
        Assert.Throws<DomaineException>(() => UnEvenement(fin: Debut.AddHours(-1)));
    }

    [Fact]
    public void Sans_fin_l_evenement_est_passe_le_lendemain()
    {
        Evenement evenement = UnEvenement();

        Assert.False(evenement.EstPasse(Debut.AddHours(4)));   // 23 h, même soir
        Assert.True(evenement.EstPasse(Debut.AddHours(5)));    // minuit
    }

    [Fact]
    public void Avec_une_fin_l_evenement_est_passe_apres_cette_fin()
    {
        Evenement evenement = UnEvenement(fin: Debut.AddHours(2));

        Assert.False(evenement.EstPasse(Debut.AddHours(1)));
        Assert.True(evenement.EstPasse(Debut.AddHours(2)));
    }

    [Fact]
    public void Un_evenement_annule_le_reste()
    {
        Evenement evenement = UnEvenement();

        evenement.Annuler();

        Assert.True(evenement.EstAnnule);
    }
}