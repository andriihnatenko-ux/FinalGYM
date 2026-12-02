using Domain.Exercises;
using Domain.MuscleGroups;

namespace Tests.Data.Exercises;

public static class ExercisesTestData
{
    public static Exercise FirstTestExercise(MuscleGroupId muscleGroupId) =>
        Create(
            ExerciseId.New(),
            "First test exercise",
            caloriesPerHour: 300,
            requiresEquipment: true,
            sets: 3,
            reps: 10,
            muscleGroupId);

    public static Exercise SecondTestExercise(MuscleGroupId muscleGroupId) =>
        Create(
            ExerciseId.New(),
            "Second test exercise",
            caloriesPerHour: 400,
            requiresEquipment: false,
            sets: 4,
            reps: 12,
            muscleGroupId);

    public static Exercise ThirdTestExercise(MuscleGroupId muscleGroupId) =>
        Create(
            ExerciseId.New(),
            "Third test exercise",
            caloriesPerHour: 500,
            requiresEquipment: true,
            sets: 5,
            reps: 15,
            muscleGroupId);

    public static Exercise FourthTestExercise(MuscleGroupId muscleGroupId) =>
        Create(
            ExerciseId.New(),
            "Fourth test exercise",
            caloriesPerHour: 600,
            requiresEquipment: false,
            sets: 6,
            reps: 20,
            muscleGroupId);

    private static Exercise Create(
        ExerciseId id,
        string title,
        int caloriesPerHour,
        bool requiresEquipment,
        int sets,
        int reps,
        MuscleGroupId muscleGroupId)
    {
        var exercise = Exercise.New(
            id,
            title,
            $"{title} description",
            caloriesPerHour,
            requiresEquipment,
            sets,
            reps);

        exercise.SyncMuscleGroups([muscleGroupId]);

        return exercise;
    }
}
