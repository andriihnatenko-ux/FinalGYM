using Domain.Clients;
using Domain.Workouts;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new ClientId(x));

        builder.Property(x => x.FirstName)
            .HasColumnType("varchar(100)")
            .IsRequired();

        builder.Property(x => x.LastName)
            .HasColumnType("varchar(100)")
            .IsRequired();

        builder.Property(x => x.Age)
            .IsRequired();

        builder.Property(x => x.HeightCm)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.WeightKg)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.BodyFatPercentage)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.Gender)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.WorkoutId)
            .HasConversion(x => x!.Value, x => new WorkoutId(x));

        builder.Property(x => x.CreatedAt)
            .HasConversion(new DateTimeUtcConverter())
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasConversion(new NullableDateTimeUtcConverter())
            .HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.Workout)
            .WithMany()
            .HasForeignKey(x => x.WorkoutId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.LastName);
        builder.HasIndex(x => x.FirstName);
    }
}
