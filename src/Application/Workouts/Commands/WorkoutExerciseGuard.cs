using Application.Common.Interfaces.Repositories;
using Domain.Exercises;

namespace Application.Workouts.Commands;

internal static class WorkoutExerciseGuard
{
    public static async Task<IReadOnlyList<ExerciseId>> FindMissing(
        IExerciseRepository exerciseRepository,
        IReadOnlyCollection<ExerciseId> exerciseIds,
        CancellationToken cancellationToken)
    {
        var distinctIds = exerciseIds.Distinct().ToList();

        var existingExercises = await exerciseRepository.GetByIds(distinctIds, cancellationToken);
        var existingIds = existingExercises.Select(x => x.Id).ToHashSet();

        return distinctIds.Where(id => !existingIds.Contains(id)).ToList();
    }
}
