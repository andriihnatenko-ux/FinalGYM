using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Exercises;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ExerciseRepository(ApplicationDbContext context) : IExerciseRepository, IExerciseQueries
{
    public async Task<IReadOnlyList<Exercise>> GetAll(string? search, CancellationToken cancellationToken)
    {
        var query = context.Exercises
            .AsNoTracking()
            .Include(x => x.MuscleGroups)
            .ThenInclude(x => x.MuscleGroup)
            .Include(x => x.Images)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Title, pattern));
        }

        return await query
            .OrderBy(x => x.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Exercise>> GetById(ExerciseId id, CancellationToken cancellationToken)
    {
        var entity = await context.Exercises
            .Include(x => x.MuscleGroups)
            .ThenInclude(x => x.MuscleGroup)
            .Include(x => x.Images)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? Option<Exercise>.None : entity;
    }

    public async Task<Option<Exercise>> GetByTitle(string title, CancellationToken cancellationToken)
    {
        var entity = await context.Exercises
            .FirstOrDefaultAsync(x => x.Title == title, cancellationToken);

        return entity is null ? Option<Exercise>.None : entity;
    }

    public async Task<IReadOnlyList<Exercise>> GetByIds(
        IReadOnlyCollection<ExerciseId> ids,
        CancellationToken cancellationToken)
    {
        return await context.Exercises
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<Exercise> Add(Exercise exercise, CancellationToken cancellationToken)
    {
        await context.Exercises.AddAsync(exercise, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return exercise;
    }

    public async Task<Exercise> Update(Exercise exercise, CancellationToken cancellationToken)
    {
        if (context.Entry(exercise).State == EntityState.Detached)
        {
            context.Exercises.Update(exercise);
        }

        await context.SaveChangesAsync(cancellationToken);

        return exercise;
    }

    public async Task Delete(Exercise exercise, CancellationToken cancellationToken)
    {
        context.Exercises.Remove(exercise);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddImage(ExerciseImage image, CancellationToken cancellationToken)
    {
        await context.ExerciseImages.AddAsync(image, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
