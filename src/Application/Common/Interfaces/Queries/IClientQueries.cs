using Domain.Clients;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IClientQueries
{
    Task<IReadOnlyList<Client>> GetAll(string? search, CancellationToken cancellationToken);

    Task<Option<Client>> GetById(ClientId id, CancellationToken cancellationToken);
}
