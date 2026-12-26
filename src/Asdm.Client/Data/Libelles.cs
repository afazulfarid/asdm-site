using Asdm.Client.Models;

namespace Asdm.Client.Data;

/// <summary>Les noms affichés aux visiteurs pour les valeurs reçues de l'API (« EauEtAssainissement »…).</summary>
public static class Libelles
{
    public static string Domaine(DomaineProjet domaine) => domaine switch
    {
        DomaineProjet.Education => "Éducation",
        DomaineProjet.Sante => "Santé",
        DomaineProjet.EauEtAssainissement => "Eau et assainissement",
        DomaineProjet.CultureEtJeunesse => "Culture et jeunesse",
        DomaineProjet.AideAuxPlusDemunis => "Aide aux plus démunis",
        _ => domaine.ToString(),
    };

    public static string Sujet(SujetContact sujet) => sujet switch
    {
        SujetContact.Benevolat => "Bénévolat",
        _ => sujet.ToString(),
    };
}