using Application.Common.Interfaces.Repositories;
using Application.Workouts.Exceptions;
using Domain.Workouts;
using LanguageExt;
using MediatR;

namespace Application.Workouts.Commands;

public record CreateWorkoutCommand : IRequest<Either<WorkoutException, Workout>>
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required DateTime ScheduledAt { get; init; }
    public required IReadOnlyList<WorkoutExerciseInput> Exercises { get; init; }
}

public class CreateWorkoutCommandHandler(
    IWorkoutRepository workoutRepository,
    IExerciseRepository exerciseRepository)
    : IRequestHandler<CreateWorkoutCommand, Either<WorkoutException, Workout>>
{
    public async Task<Either<WorkoutException, Workout>> Handle(
        CreateWorkoutCommand request,
        CancellationToken cancellationToken)
    {
        var existingWorkout = await workoutRepository.GetByName(request.Name, cancellationToken);

        return await existingWorkout.Match<Task<Either<WorkoutException, Workout>>>(
            Some: _ => Task.FromResult<Either<WorkoutException, Workout>>(
                new WorkoutAlreadyExistsException(WorkoutId.Empty(), request.Name)),
            None: () => CreateEntity(request, cancellationToken));
    }

    private async Task<Either<WorkoutException, Workout>> CreateEntity(
        CreateWorkoutCommand request,
        CancellationToken cancellationToken)
    {
        var missingExerciseIds = await WorkoutExerciseGuard.FindMissing(
            exerciseRepository,
            request.Exercises.Select(x => x.ToExerciseId()).ToList(),
            cancellationToken);

        if (missingExerciseIds.Count > 0)
        {
            return new WorkoutExercisesNotFoundException(WorkoutId.Empty(), missingExerciseIds);
        }

        try
        {
            var workout = Workout.New(
                WorkoutId.New(),
                request.Name,
                request.Description,
                request.ScheduledAt);

            workout.SyncExercises(request.Exercises.Select(x =>
                WorkoutExercise.Create(
                    workout.Id,
                    x.ToExerciseId(),
                    x.Sets,
                    x.Reps)));

            await workoutRepository.Add(workout, cancellationToken);

            var reloadedWorkout = await workoutRepository.GetById(workout.Id, cancellationToken);
            return reloadedWorkout.Match(x => x, () => workout);
        }
        catch (Exception exception)
        {
            return new WorkoutUnhandledException(WorkoutId.Empty(), exception);
        }
    }
}
