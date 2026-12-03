using Domain.Exercises;
using Domain.Workouts;

namespace Tests.Data.Workouts;

public static class WorkoutsTestData
{
    public static Workout FirstTestWorkout(ExerciseId exerciseId) =>
        Create(
            "First test workout",
            [(exerciseId, 3, 10)]);

    public static Workout SecondTestWorkout(ExerciseId exerciseId) =>
        Create(
            "Second test workout",
            [(exerciseId, 4, 12)]);

    private static Workout Create(
        string name,
        IReadOnlyList<(ExerciseId ExerciseId, int Sets, int Reps)> exercises)
    {
        var workout = Workout.New(
            WorkoutId.New(),
            name,
            $"{name} description",
            DateTime.UtcNow.AddDays(1));

        workout.SyncExercises(exercises.Select(x =>
            WorkoutExercise.Create(workout.Id, x.ExerciseId, x.Sets, x.Reps)));

        return workout;
    }
}
