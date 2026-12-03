using Domain.Exercises;

namespace Domain.Workouts;

public class WorkoutExercise
{
    public WorkoutId WorkoutId { get; private set; }
    public ExerciseId ExerciseId { get; private set; }
    public int Sets { get; private set; }
    public int Reps { get; private set; }
    public Workout Workout { get; private set; } = null!;
    public Exercise Exercise { get; private set; } = null!;

    private WorkoutExercise()
    {
        WorkoutId = WorkoutId.Empty();
        ExerciseId = ExerciseId.Empty();
    }

    private WorkoutExercise(WorkoutId workoutId, ExerciseId exerciseId, int sets, int reps)
    {
        WorkoutId = workoutId;
        ExerciseId = exerciseId;
        Sets = sets;
        Reps = reps;
    }

    public static WorkoutExercise Create(
        WorkoutId workoutId,
        ExerciseId exerciseId,
        int sets,
        int reps)
    {
        return new WorkoutExercise(workoutId, exerciseId, sets, reps);
    }

    public void UpdateDetails(int sets, int reps)
    {
        Sets = sets;
        Reps = reps;
    }
}
