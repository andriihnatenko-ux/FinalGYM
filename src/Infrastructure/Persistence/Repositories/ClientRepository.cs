using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Clients;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ClientRepository(ApplicationDbContext context) : IClientRepository, IClientQueries
{
    public async Task<IReadOnlyList<Client>> GetAll(string? search, CancellationToken cancellationToken)
    {
        var query = context.Clients
            .AsNoTracking()
            .Include(x => x.Workout)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.FirstName, pattern) ||
                EF.Functions.ILike(x.LastName, pattern));
        }

        return await query
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Client>> GetById(ClientId id, CancellationToken cancellationToken)
    {
        var entity = await context.Clients
            .Include(x => x.Workout)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? Option<Client>.None : entity;
    }

    public async Task<Client> Add(Client client, CancellationToken cancellationToken)
    {
        await context.Clients.AddAsync(client, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return client;
    }

    public async Task<Client> Update(Client client, CancellationToken cancellationToken)
    {
        if (context.Entry(client).State == EntityState.Detached)
        {
            context.Clients.Update(client);
        }

        await context.SaveChangesAsync(cancellationToken);
        return client;
    }

    public async Task Delete(Client client, CancellationToken cancellationToken)
    {
        context.Clients.Remove(client);
        await context.SaveChangesAsync(cancellationToken);
    }
}
