using Application.Common.Interfaces.Repositories;
using Application.Clients.Exceptions;
using Domain.Clients;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Clients.Commands;

public record DeleteClientCommand : IRequest<Either<ClientException, Unit>>
{
    public required Guid Id { get; init; }
}

public class DeleteClientCommandHandler(IClientRepository clientRepository)
    : IRequestHandler<DeleteClientCommand, Either<ClientException, Unit>>
{
    public async Task<Either<ClientException, Unit>> Handle(
        DeleteClientCommand request,
        CancellationToken cancellationToken)
    {
        var clientId = new ClientId(request.Id);
        var clientOption = await clientRepository.GetById(clientId, cancellationToken);

        return await clientOption.Match<Task<Either<ClientException, Unit>>>(
            Some: client => DeleteEntity(client, cancellationToken),
            None: () => Task.FromResult<Either<ClientException, Unit>>(
                new ClientNotFoundException(clientId)));
    }

    private async Task<Either<ClientException, Unit>> DeleteEntity(
        Client client,
        CancellationToken cancellationToken)
    {
        try
        {
            await clientRepository.Delete(client, cancellationToken);
            return Unit.Default;
        }
        catch (Exception exception)
        {
            return new ClientUnhandledException(client.Id, exception);
        }
    }
}
