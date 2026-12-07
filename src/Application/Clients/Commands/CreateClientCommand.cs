using Application.Common.Interfaces.Repositories;
using Application.Clients.Exceptions;
using Domain.Clients;
using Domain.Workouts;
using LanguageExt;
using MediatR;

namespace Application.Clients.Commands;

public record CreateClientCommand : IRequest<Either<ClientException, Client>>
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required int Age { get; init; }
    public required decimal HeightCm { get; init; }
    public required decimal WeightKg { get; init; }
    public required decimal BodyFatPercentage { get; init; }
    public required string Gender { get; init; }
    public Guid? WorkoutId { get; init; }
}

public class CreateClientCommandHandler(
    IClientRepository clientRepository,
    IWorkoutRepository workoutRepository)
    : IRequestHandler<CreateClientCommand, Either<ClientException, Client>>
{
    public async Task<Either<ClientException, Client>> Handle(
        CreateClientCommand request,
        CancellationToken cancellationToken)
    {
        Workout? workout = null;

        if (request.WorkoutId is { } workoutIdValue)
        {
            var workoutId = new WorkoutId(workoutIdValue);
            var workoutOption = await workoutRepository.GetById(workoutId, cancellationToken);

            if (workoutOption.IsNone)
            {
                return new ClientWorkoutNotFoundException(ClientId.Empty(), workoutId);
            }

            workout = workoutOption.Match<Workout?>(x => x, () => null);
        }

        try
        {
            var client = Client.New(
                ClientId.New(),
                request.FirstName,
                request.LastName,
                request.Age,
                request.HeightCm,
                request.WeightKg,
                request.BodyFatPercentage,
                request.Gender,
                workout);

            await clientRepository.Add(client, cancellationToken);

            var reloadedClient = await clientRepository.GetById(client.Id, cancellationToken);
            return reloadedClient.Match(x => x, () => client);
        }
        catch (Exception exception)
        {
            return new ClientUnhandledException(ClientId.Empty(), exception);
        }
    }
}
