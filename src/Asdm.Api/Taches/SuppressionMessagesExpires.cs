using Asdm.Application.Commun;
using Asdm.Application.Contact;

namespace Asdm.Api.Taches;

/// <summary>
/// Tâche planifiée (RGPD) : supprime les messages de contact plus vieux que la durée de conservation,
/// au démarrage de l'API puis toutes les 24 heures.
/// </summary>
/// <remarks>
/// <para>
/// Un service d'arrière-plan (<see cref="BackgroundService"/>) est un SINGLETON : il vit aussi longtemps que l'API.
/// Il ne peut donc pas recevoir directement le cas d'usage, qui est Scoped (il utilise le DbContext d'une requête).
/// Le garder pendant des jours serait une « dépendance captive » : un DbContext jamais libéré, qui grossit
/// et voit des données périmées. On crée plutôt un scope neuf à chaque passage, comme le ferait une requête HTTP.
/// </para>
/// <para>
/// Sur Azure, l'API peut s'endormir faute de visiteurs : le passage du démarrage rattrape alors les jours manqués.
/// </para>
/// </remarks>
internal sealed partial class SuppressionMessagesExpires(
    IServiceScopeFactory scopes,
    TimeProvider horloge,
    ILogger<SuppressionMessagesExpires> journal) : BackgroundService
{
    public static readonly TimeSpan Intervalle = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken arret)
    {
        // PeriodicTimer prend l'horloge injectée : un test pourrait avancer le temps sans attendre 24 heures.
        using PeriodicTimer minuteur = new(Intervalle, horloge);
        do
        {
            await ExecuterUneFoisAsync(arret);
        }
        while (await minuteur.WaitForNextTickAsync(arret));
    }

    /// <summary>Un passage de la tâche. Une panne est journalisée, sans arrêter l'API : on réessaiera demain.</summary>
    internal async Task ExecuterUneFoisAsync(CancellationToken arret)
    {
        try
        {
            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            Resultat<int> resultat = await scope.ServiceProvider
                .GetRequiredService<SupprimerMessagesExpires>()
                .ExecuterAsync(arret);

            if (resultat.EstReussi)
            {
                JournaliserSuppression(resultat.Valeur);
            }
            else
            {
                JournaliserRefus(resultat.Erreur!.Message);
            }
        }
        catch (Exception e) when (!arret.IsCancellationRequested)
        {
            JournaliserPanne(e);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "RGPD : {Nombre} message(s) de contact expiré(s) supprimé(s).")]
    private partial void JournaliserSuppression(int nombre);

    [LoggerMessage(Level = LogLevel.Error, Message = "RGPD : suppression des messages expirés refusée : {Raison}")]
    private partial void JournaliserRefus(string raison);

    [LoggerMessage(Level = LogLevel.Error, Message = "RGPD : la suppression des messages expirés a échoué. Nouvel essai dans 24 heures.")]
    private partial void JournaliserPanne(Exception erreur);
}