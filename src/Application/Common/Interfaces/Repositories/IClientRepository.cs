using Domain.Clients;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IClientRepository
{
    Task<Option<Client>> GetById(ClientId id, CancellationToken cancellationToken);

    Task<Client> Add(Client client, CancellationToken cancellationToken);

    Task<Client> Update(Client client, CancellationToken cancellationToken);

    Task Delete(Client client, CancellationToken cancellationToken);
}
