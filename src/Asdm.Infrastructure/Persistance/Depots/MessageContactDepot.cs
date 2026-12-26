using Asdm.Application.Commun;
using Asdm.Application.Contact;
using Asdm.Domain.Contact;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance.Depots;

internal sealed class MessageContactDepot(AsdmDbContext db) : IMessageContactReader, IMessageContactWriter
{
    public async Task<Page<MessageContactDto>> ListerAsync(int numero, int taille, CancellationToken annulation)
    {
        IQueryable<MessageContact> messages = db.MessagesContact.AsNoTracking();

        int total = await messages.CountAsync(annulation);
        List<MessageContact> page = await messages
            .OrderByDescending(m => m.RecuLe)
            .ThenBy(m => m.Id)
            .Skip((numero - 1) * taille)
            .Take(taille)
            .ToListAsync(annulation);

        return new Page<MessageContactDto>([.. page.Select(VersDto)], numero, taille, total);
    }

    public Task<int> CompterNonLusAsync(CancellationToken annulation) =>
        db.MessagesContact.CountAsync(m => m.LuLe == null, annulation);

    public Task<MessageContact?> TrouverAsync(Guid id, CancellationToken annulation) =>
        db.MessagesContact.FirstOrDefaultAsync(m => m.Id == id, annulation);

    public async Task<IReadOnlyList<MessageContact>> ListerRecusAvantAsync(DateTimeOffset limite, CancellationToken annulation) =>
        await db.MessagesContact.Where(m => m.RecuLe < limite).ToListAsync(annulation);

    public void Ajouter(MessageContact message) => db.MessagesContact.Add(message);

    public void Supprimer(MessageContact message) => db.MessagesContact.Remove(message);

    private static MessageContactDto VersDto(MessageContact m) =>
        new(m.Id, m.Nom, m.Email.Valeur, m.Sujet, m.Message, m.RecuLe, m.EstLu);
}