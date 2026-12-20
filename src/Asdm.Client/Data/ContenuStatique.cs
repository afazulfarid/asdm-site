using Asdm.Client.Models;

namespace Asdm.Client.Data;

/// <summary>
/// Contenus du module 2, écrits en dur.
/// Les missions et la démarche restent fixes (elles viennent des statuts).
/// Les campagnes et événements sont des EXEMPLES : à partir des modules 7 et 11,
/// ils viendront de l'API, de la base de données et de HelloAsso.
/// </summary>
public static class ContenuStatique
{
    public static IReadOnlyList<Mission> Missions { get; } =
    [
        new(IconeMission.Projet, "Développer Fomboni",
            "Initier et soutenir des projets et initiatives ayant pour finalité le développement tous azimuts de la ville de Fomboni."),
        new(IconeMission.Cooperation, "Coopérer entre deux rives",
            "Promouvoir la coopération, les échanges culturels et le co-développement entre les villes françaises et Fomboni."),
        new(IconeMission.Membres, "Faire vivre la solidarité",
            "Promouvoir les échanges et la solidarité entre les membres de l'association."),
        new(IconeMission.Accompagnement, "Accompagner nos adhérents",
            "Assister et soutenir nos adhérents, notamment sur le plan administratif et social, et favoriser leur insertion sociale et culturelle."),
        new(IconeMission.Coeur, "Aider les plus démunis",
            "Réaliser des opérations d'entraide aux plus démunis et aux exclus, sans aucune distinction."),
        new(IconeMission.Plus, "Et bien plus",
            "Toute action se rattachant à ces objectifs et favorisant le développement de l'ASDM."),
    ];

    public static IReadOnlyList<EtapeProjet> Etapes { get; } =
    [
        new("Écouter", "Les besoins sont identifiés avec les habitants et les acteurs locaux de Fomboni."),
        new("Construire", "L'association monte le projet et cherche des partenaires, en France comme aux Comores."),
        new("Financer", "Cotisations, dons et événements solidaires financent l'action."),
        new("Rendre compte", "Les adhérents et donateurs sont informés de l'avancée et du résultat."),
    ];

    public static IReadOnlyList<string> Domaines { get; } =
        ["Éducation", "Santé", "Eau et assainissement", "Culture et jeunesse", "Aide aux plus démunis"];

    // EXEMPLES issus de la maquette : montants fictifs.
    public static IReadOnlyList<Campagne> Campagnes { get; } =
    [
        new(TypeCampagne.Don, "Fonds de solidarité pour Fomboni",
            "Chaque don finance les projets de développement et l'aide aux plus démunis.",
            MontantCollecte: 1840, Objectif: 5000, Participants: 37, Url: Association.UrlHelloAsso, MiseEnAvant: true),
        new(TypeCampagne.EvenementCulturel, "Soirée culturelle comorienne",
            "Événement ouvert à tous, billetterie gérée par HelloAsso.",
            MontantCollecte: 450, Objectif: null, Participants: 45, Url: Association.UrlHelloAsso),
    ];

    // Aucun événement réel pour l'instant : le bureau les ajoutera depuis l'espace admin (module 9).
    public static IReadOnlyList<Evenement> Evenements { get; } = [];
}
