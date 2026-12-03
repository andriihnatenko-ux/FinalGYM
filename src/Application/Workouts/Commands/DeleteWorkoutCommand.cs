using Application.Common.Interfaces.Repositories;
using Application.Workouts.Exceptions;
using Domain.Workouts;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Workouts.Commands;

public record DeleteWorkoutCommand : IRequest<Either<WorkoutException, Unit>>
{
    public required Guid Id { get; init; }
}

public class DeleteWorkoutCommandHandler(IWorkoutRepository workoutRepository)
    : IRequestHandler<DeleteWorkoutCommand, Either<WorkoutException, Unit>>
{
    public async Task<Either<WorkoutException, Unit>> Handle(
        DeleteWorkoutCommand request,
        CancellationToken cancellationToken)
    {
        var workoutId = new WorkoutId(request.Id);
        var workoutOption = await workoutRepository.GetById(workoutId, cancellationToken);

        return await workoutOption.Match<Task<Either<WorkoutException, Unit>>>(
            Some: workout => DeleteEntity(workout, cancellationToken),
            None: () => Task.FromResult<Either<WorkoutException, Unit>>(
                new WorkoutNotFoundException(workoutId)));
    }

    private async Task<Either<WorkoutException, Unit>> DeleteEntity(
        Workout workout,
        CancellationToken cancellationToken)
    {
        try
        {
            await workoutRepository.Delete(workout, cancellationToken);
            return Unit.Default;
        }
        catch (Exception exception)
        {
            return new WorkoutUnhandledException(workout.Id, exception);
        }
    }
}
