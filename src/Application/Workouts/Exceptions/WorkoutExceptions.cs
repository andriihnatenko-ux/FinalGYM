using Domain.Exercises;
using Domain.Workouts;

namespace Application.Workouts.Exceptions;

public abstract class WorkoutException(
    WorkoutId workoutId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public WorkoutId WorkoutId { get; } = workoutId;
}

public class WorkoutAlreadyExistsException(WorkoutId workoutId, string name)
    : WorkoutException(workoutId, $"Workout with name '{name}' already exists");

public class WorkoutNotFoundException(WorkoutId workoutId)
    : WorkoutException(workoutId, $"Workout not found under id {workoutId}");

public class WorkoutExercisesNotFoundException(
    WorkoutId workoutId,
    IReadOnlyList<ExerciseId> missingExerciseIds)
    : WorkoutException(
        workoutId,
        $"Exercises not found: {string.Join(", ", missingExerciseIds)}")
{
    public IReadOnlyList<ExerciseId> MissingExerciseIds { get; } = missingExerciseIds;
}

public class WorkoutUnhandledException(WorkoutId workoutId, Exception? innerException = null)
    : WorkoutException(
        workoutId,
        $"Unhandled exception under workout {workoutId}",
        innerException);
