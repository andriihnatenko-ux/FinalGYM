using System.Reflection;
using Domain.Clients;
using Domain.Exercises;
using Domain.Workouts;
using Microsoft.EntityFrameworkCore;
using MuscleGroupEntity = Domain.MuscleGroups.MuscleGroup;

namespace Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Exercise> Exercises { get; init; }

    public DbSet<MuscleGroupEntity> MuscleGroups { get; init; }

    public DbSet<ExerciseMuscleGroup> ExerciseMuscleGroups { get; init; }

    public DbSet<ExerciseImage> ExerciseImages { get; init; }

    public DbSet<Workout> Workouts { get; init; }

    public DbSet<WorkoutExercise> WorkoutExercises { get; init; }

    public DbSet<Client> Clients { get; init; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}
