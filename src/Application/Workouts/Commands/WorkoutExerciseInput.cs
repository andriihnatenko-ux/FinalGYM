using Domain.Exercises;

namespace Application.Workouts.Commands;

public record WorkoutExerciseInput(Guid ExerciseId, int Sets, int Reps)
{
    public ExerciseId ToExerciseId() => new(ExerciseId);
}
