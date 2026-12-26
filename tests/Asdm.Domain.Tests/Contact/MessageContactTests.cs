using Asdm.Domain.Commun;
using Asdm.Domain.Contact;

namespace Asdm.Domain.Tests.Contact;

public class MessageContactTests
{
    private static MessageContact UnMessage() =>
        MessageContact.Recevoir(
            "Fatima", "fatima@exemple.fr", SujetContact.Partenariat, "Bonjour, notre entreprise souhaite vous aider.", Dates.Aujourdhui);

    [Fact]
    public void Un_message_recu_n_est_pas_encore_lu()
    {
        MessageContact message = UnMessage();

        Assert.False(message.EstLu);
        Assert.Equal(Dates.Aujourdhui, message.RecuLe);
        Assert.Equal("fatima@exemple.fr", message.Email.Valeur);
    }

    [Fact]
    public void Refuse_un_message_trop_court()
    {
        Assert.Throws<DomaineException>(
            () => MessageContact.Recevoir("Fatima", "fatima@exemple.fr", SujetContact.Information, "Salut", Dates.Aujourdhui));
    }

    [Fact]
    public void Refuse_une_adresse_e_mail_invalide()
    {
        Assert.Throws<DomaineException>(
            () => MessageContact.Recevoir("Fatima", "fatima", SujetContact.Information, "Un message assez long.", Dates.Aujourdhui));
    }

    [Fact]
    public void Garde_la_date_de_premiere_lecture()
    {
        MessageContact message = UnMessage();

        message.MarquerCommeLu(Dates.Aujourdhui.AddDays(1));
        message.MarquerCommeLu(Dates.Aujourdhui.AddDays(2));

        Assert.Equal(Dates.Aujourdhui.AddDays(1), message.LuLe);
    }

    [Fact]
    public void Doit_etre_supprime_apres_la_duree_de_conservation()
    {
        MessageContact message = UnMessage();
        TimeSpan unAn = TimeSpan.FromDays(365);

        Assert.False(message.DoitEtreSupprime(Dates.Aujourdhui.AddDays(364), unAn));
        Assert.True(message.DoitEtreSupprime(Dates.Aujourdhui.AddDays(365), unAn));
    }

    [Fact]
    public void Refuse_une_duree_de_conservation_nulle()
    {
        Assert.Throws<DomaineException>(() => UnMessage().DoitEtreSupprime(Dates.Aujourdhui, TimeSpan.Zero));
    }
}