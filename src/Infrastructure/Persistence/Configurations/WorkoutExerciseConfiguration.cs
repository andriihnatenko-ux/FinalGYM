using Domain.Exercises;
using Domain.Workouts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class WorkoutExerciseConfiguration : IEntityTypeConfiguration<WorkoutExercise>
{
    public void Configure(EntityTypeBuilder<WorkoutExercise> builder)
    {
        builder.ToTable("workout_exercises");

        builder.HasKey(x => new { x.WorkoutId, x.ExerciseId });

        builder.Property(x => x.WorkoutId)
            .HasConversion(x => x.Value, x => new WorkoutId(x));

        builder.Property(x => x.ExerciseId)
            .HasConversion(x => x.Value, x => new ExerciseId(x));

        builder.Property(x => x.Sets).IsRequired();
        builder.Property(x => x.Reps).IsRequired();

        builder.HasOne(x => x.Workout)
            .WithMany(x => x.Exercises)
            .HasForeignKey(x => x.WorkoutId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Exercise)
            .WithMany()
            .HasForeignKey(x => x.ExerciseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
