using Domain.Workouts;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IWorkoutRepository
{
    Task<Option<Workout>> GetById(WorkoutId id, CancellationToken cancellationToken);

    Task<Option<Workout>> GetByName(string name, CancellationToken cancellationToken);

    Task<Workout> Add(Workout workout, CancellationToken cancellationToken);

    Task<Workout> Update(Workout workout, CancellationToken cancellationToken);

    Task Delete(Workout workout, CancellationToken cancellationToken);
}
