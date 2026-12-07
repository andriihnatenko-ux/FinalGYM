using Application.Common.Interfaces.Repositories;
using Application.Clients.Exceptions;
using Domain.Clients;
using Domain.Workouts;
using LanguageExt;
using MediatR;

namespace Application.Clients.Commands;

public record UpdateClientCommand : IRequest<Either<ClientException, Client>>
{
    public required Guid Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required int Age { get; init; }
    public required decimal HeightCm { get; init; }
    public required decimal WeightKg { get; init; }
    public required decimal BodyFatPercentage { get; init; }
    public required string Gender { get; init; }
    public Guid? WorkoutId { get; init; }
}

public class UpdateClientCommandHandler(
    IClientRepository clientRepository,
    IWorkoutRepository workoutRepository)
    : IRequestHandler<UpdateClientCommand, Either<ClientException, Client>>
{
    public async Task<Either<ClientException, Client>> Handle(
        UpdateClientCommand request,
        CancellationToken cancellationToken)
    {
        var clientId = new ClientId(request.Id);
        var clientOption = await clientRepository.GetById(clientId, cancellationToken);

        return await clientOption.Match<Task<Either<ClientException, Client>>>(
            Some: client => UpdateEntity(client, request, cancellationToken),
            None: () => Task.FromResult<Either<ClientException, Client>>(
                new ClientNotFoundException(clientId)));
    }

    private async Task<Either<ClientException, Client>> UpdateEntity(
        Client client,
        UpdateClientCommand request,
        CancellationToken cancellationToken)
    {
        Workout? workout = null;

        if (request.WorkoutId is { } workoutIdValue)
        {
            var workoutId = new WorkoutId(workoutIdValue);
            var workoutOption = await workoutRepository.GetById(workoutId, cancellationToken);

            if (workoutOption.IsNone)
            {
                return new ClientWorkoutNotFoundException(client.Id, workoutId);
            }

            workout = workoutOption.Match<Workout?>(x => x, () => null);
        }

        try
        {
            client.UpdateDetails(
                request.FirstName,
                request.LastName,
                request.Age,
                request.HeightCm,
                request.WeightKg,
                request.BodyFatPercentage,
                request.Gender,
                workout);

            await clientRepository.Update(client, cancellationToken);

            var reloadedClient = await clientRepository.GetById(client.Id, cancellationToken);
            return reloadedClient.Match(x => x, () => client);
        }
        catch (Exception exception)
        {
            return new ClientUnhandledException(client.Id, exception);
        }
    }
}
