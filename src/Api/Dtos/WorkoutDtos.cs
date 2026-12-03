using System.ComponentModel.DataAnnotations;
using Domain.Workouts;

namespace Api.Dtos;

public record WorkoutDto(
    Guid Id,
    string Name,
    string Description,
    DateTime ScheduledAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<WorkoutExerciseDto> Exercises)
{
    public static WorkoutDto FromDomainModel(Workout workout) =>
        new(
            workout.Id.Value,
            workout.Name,
            workout.Description,
            workout.ScheduledAt,
            workout.CreatedAt,
            workout.UpdatedAt,
            workout.Exercises
                .Select(WorkoutExerciseDto.FromDomainModel)
                .ToList());
}

public record WorkoutExerciseDto(
    Guid ExerciseId,
    string ExerciseTitle,
    int Sets,
    int Reps)
{
    public static WorkoutExerciseDto FromDomainModel(WorkoutExercise exercise) =>
        new(
            exercise.ExerciseId.Value,
            exercise.Exercise?.Title ?? string.Empty,
            exercise.Sets,
            exercise.Reps);
}

public record WorkoutExerciseInputDto(
    [Required] Guid ExerciseId,
    [Range(1, 100)] int Sets,
    [Range(1, 100)] int Reps);

public record CreateWorkoutDto(
    [Required, MinLength(3), MaxLength(255)] string Name,
    [Required, MinLength(3), MaxLength(500)] string Description,
    DateTime ScheduledAt,
    [Required, MinLength(1)] IReadOnlyList<WorkoutExerciseInputDto> Exercises);

public record UpdateWorkoutDto(
    [Required, MinLength(3), MaxLength(255)] string Name,
    [Required, MinLength(3), MaxLength(500)] string Description,
    DateTime ScheduledAt,
    [Required, MinLength(1)] IReadOnlyList<WorkoutExerciseInputDto> Exercises);
