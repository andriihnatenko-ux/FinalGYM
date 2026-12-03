using Domain.Workouts;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IWorkoutQueries
{
    Task<IReadOnlyList<Workout>> GetAll(CancellationToken cancellationToken);

    Task<Option<Workout>> GetById(WorkoutId id, CancellationToken cancellationToken);
}
