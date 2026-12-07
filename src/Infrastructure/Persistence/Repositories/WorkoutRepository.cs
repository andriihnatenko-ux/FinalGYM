using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Workouts;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class WorkoutRepository(ApplicationDbContext context) : IWorkoutRepository, IWorkoutQueries
{
    public async Task<IReadOnlyList<Workout>> GetAll(string? search, CancellationToken cancellationToken)
    {
        var query = context.Workouts
            .AsNoTracking()
            .Include(x => x.Exercises)
            .ThenInclude(x => x.Exercise)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern));
        }

        return await query
            .OrderBy(x => x.ScheduledAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Workout>> GetById(WorkoutId id, CancellationToken cancellationToken)
    {
        var entity = await context.Workouts
            .Include(x => x.Exercises)
            .ThenInclude(x => x.Exercise)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? Option<Workout>.None : entity;
    }

    public async Task<Option<Workout>> GetByName(string name, CancellationToken cancellationToken)
    {
        var entity = await context.Workouts
            .FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

        return entity is null ? Option<Workout>.None : entity;
    }

    public async Task<Workout> Add(Workout workout, CancellationToken cancellationToken)
    {
        await context.Workouts.AddAsync(workout, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return workout;
    }

    public async Task<Workout> Update(Workout workout, CancellationToken cancellationToken)
    {
        if (context.Entry(workout).State == EntityState.Detached)
        {
            context.Workouts.Update(workout);
        }

        await context.SaveChangesAsync(cancellationToken);
        return workout;
    }

    public async Task Delete(Workout workout, CancellationToken cancellationToken)
    {
        context.Workouts.Remove(workout);
        await context.SaveChangesAsync(cancellationToken);
    }
}
