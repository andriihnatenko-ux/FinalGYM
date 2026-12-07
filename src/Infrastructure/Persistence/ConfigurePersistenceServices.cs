using Application.Common.Interfaces;
using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Infrastructure.Persistence;

public static class ConfigurePersistenceServices
{
    public static void AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseSettings>()
            .Bind(configuration.GetSection(DatabaseSettings.SectionName))
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.DefaultConnection),
                "Connection string 'ConnectionStrings:DefaultConnection' is not configured.")
            .ValidateOnStart();

        var databaseSettings = configuration
            .GetSection(DatabaseSettings.SectionName)
            .Get<DatabaseSettings>()
            ?? throw new InvalidOperationException("Database settings are not configured.");

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(databaseSettings.DefaultConnection);
        var dataSource = dataSourceBuilder.Build();

        services.AddDbContext<ApplicationDbContext>(options => options
            .UseNpgsql(
                dataSource,
                builder => builder.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName))
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(warnings =>
            {
                warnings.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning);
                warnings.Ignore(RelationalEventId.PendingModelChangesWarning);
            }));

        services.AddScoped<ApplicationDbContextInitialiser>();
        services.AddScoped<ITransactionManager, EfTransactionManager>();
        services.AddRepositories();
    }

    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<ExerciseRepository>();
        services.AddScoped<IExerciseRepository>(provider => provider.GetRequiredService<ExerciseRepository>());
        services.AddScoped<IExerciseQueries>(provider => provider.GetRequiredService<ExerciseRepository>());
        services.AddScoped<MuscleGroupRepository>();
        services.AddScoped<IMuscleGroupRepository>(provider => provider.GetRequiredService<MuscleGroupRepository>());
        services.AddScoped<IMuscleGroupQueries>(provider => provider.GetRequiredService<MuscleGroupRepository>());
        services.AddScoped<WorkoutRepository>();
        services.AddScoped<IWorkoutRepository>(provider => provider.GetRequiredService<WorkoutRepository>());
        services.AddScoped<IWorkoutQueries>(provider => provider.GetRequiredService<WorkoutRepository>());
        services.AddScoped<ClientRepository>();
        services.AddScoped<IClientRepository>(provider => provider.GetRequiredService<ClientRepository>());
        services.AddScoped<IClientQueries>(provider => provider.GetRequiredService<ClientRepository>());
    }
}
