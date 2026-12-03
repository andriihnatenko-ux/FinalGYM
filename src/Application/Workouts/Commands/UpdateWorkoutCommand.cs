using Application.Common.Interfaces;
using Application.Common.Interfaces.Repositories;
using Application.Workouts.Exceptions;
using Domain.Workouts;
using LanguageExt;
using MediatR;

namespace Application.Workouts.Commands;

public record UpdateWorkoutCommand : IRequest<Either<WorkoutException, Workout>>
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required DateTime ScheduledAt { get; init; }
    public required IReadOnlyList<WorkoutExerciseInput> Exercises { get; init; }
}

public class UpdateWorkoutCommandHandler(
    IWorkoutRepository workoutRepository,
    IExerciseRepository exerciseRepository,
    ITransactionManager transactionManager)
    : IRequestHandler<UpdateWorkoutCommand, Either<WorkoutException, Workout>>
{
    public async Task<Either<WorkoutException, Workout>> Handle(
        UpdateWorkoutCommand request,
        CancellationToken cancellationToken)
    {
        var workoutId = new WorkoutId(request.Id);
        var workoutOption = await workoutRepository.GetById(workoutId, cancellationToken);

        return await workoutOption.Match<Task<Either<WorkoutException, Workout>>>(
            Some: workout => UpdateEntity(workout, request, cancellationToken),
            None: () => Task.FromResult<Either<WorkoutException, Workout>>(
                new WorkoutNotFoundException(workoutId)));
    }

    private async Task<Either<WorkoutException, Workout>> UpdateEntity(
        Workout workout,
        UpdateWorkoutCommand request,
        CancellationToken cancellationToken)
    {
        var workoutWithSameName = await workoutRepository.GetByName(request.Name, cancellationToken);

        if (workoutWithSameName.Match(x => x.Id != workout.Id, () => false))
        {
            return new WorkoutAlreadyExistsException(workout.Id, request.Name);
        }

        var missingExerciseIds = await WorkoutExerciseGuard.FindMissing(
            exerciseRepository,
            request.Exercises.Select(x => x.ToExerciseId()).ToList(),
            cancellationToken);

        if (missingExerciseIds.Count > 0)
        {
            return new WorkoutExercisesNotFoundException(workout.Id, missingExerciseIds);
        }

        try
        {
            await using var transaction = await transactionManager.BeginTransactionAsync(cancellationToken);

            workout.UpdateDetails(request.Name, request.Description, request.ScheduledAt);

            workout.SyncExercises(request.Exercises.Select(x =>
                WorkoutExercise.Create(
                    workout.Id,
                    x.ToExerciseId(),
                    x.Sets,
                    x.Reps)));

            await workoutRepository.Update(workout, cancellationToken);

            var reloadedWorkout = await workoutRepository.GetById(workout.Id, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return reloadedWorkout.Match(x => x, () => workout);
        }
        catch (Exception exception)
        {
            return new WorkoutUnhandledException(workout.Id, exception);
        }
    }
}
