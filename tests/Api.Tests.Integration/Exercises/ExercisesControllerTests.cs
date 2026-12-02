using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Exercises;
using Domain.MuscleGroups;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Exercises;
using Tests.Data.MuscleGroups;
using Xunit;

namespace Api.Tests.Integration.Exercises;

public class ExercisesControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private const string ExercisesRoute = "exercises";

    private readonly MuscleGroup _firstMuscleGroup;
    private readonly MuscleGroup _secondMuscleGroup;
    private readonly Exercise _firstTestExercise;
    private readonly Exercise _secondTestExercise;
    private readonly Exercise _thirdTestExercise;
    private readonly Exercise _fourthTestExercise;
    private readonly string _updateExerciseRoute;

    public ExercisesControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstMuscleGroup = MuscleGroupsTestData.FirstTestMuscleGroup();
        _secondMuscleGroup = MuscleGroupsTestData.SecondTestMuscleGroup();

        _firstTestExercise = ExercisesTestData.FirstTestExercise(_firstMuscleGroup.Id);
        _secondTestExercise = ExercisesTestData.SecondTestExercise(_firstMuscleGroup.Id);
        _thirdTestExercise = ExercisesTestData.ThirdTestExercise(_firstMuscleGroup.Id);
        _fourthTestExercise = ExercisesTestData.FourthTestExercise(_secondMuscleGroup.Id);

        _updateExerciseRoute = $"{ExercisesRoute}/{_secondTestExercise.Id}";
    }

    public async Task InitializeAsync()
    {
        await Context.MuscleGroups.AddRangeAsync(_firstMuscleGroup, _secondMuscleGroup);
        await Context.SaveChangesAsync();

        await Context.Exercises.AddRangeAsync(_secondTestExercise, _fourthTestExercise);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.Exercises.RemoveRange(await Context.Exercises.ToListAsync());
        await Context.SaveChangesAsync();

        Context.MuscleGroups.RemoveRange(await Context.MuscleGroups.ToListAsync());
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldCreateExercise()
    {
        // Arrange
        var request = ToCreateDto(_firstTestExercise, _firstMuscleGroup.Id);

        // Act
        var response = await Client.PostAsJsonAsync(ExercisesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<ExerciseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Title.Should().Be(request.Title);

        var dbExercise = await Context.Exercises
            .Include(x => x.MuscleGroups)
            .FirstOrDefaultAsync(x => x.Id == new ExerciseId(responseDto.Id));

        dbExercise.Should().NotBeNull();
        dbExercise!.Title.Should().Be(request.Title);
        dbExercise.Description.Should().Be(request.Description);
        dbExercise.CaloriesPerHour.Should().Be(request.CaloriesPerHour);
        dbExercise.RequiresEquipment.Should().Be(request.RequiresEquipment);
        dbExercise.Sets.Should().Be(request.Sets);
        dbExercise.Reps.Should().Be(request.Reps);
        dbExercise.MuscleGroups.Should().ContainSingle(x => x.MuscleGroupId == _firstMuscleGroup.Id);
    }

    [Fact]
    public async Task ShouldNotCreateExerciseBecauseTitleAlreadyTaken()
    {
        // Arrange
        var request = ToCreateDto(_secondTestExercise, _firstMuscleGroup.Id);

        // Act
        var response = await Client.PostAsJsonAsync(ExercisesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbExercises = await Context.Exercises
            .Where(x => x.Title == _secondTestExercise.Title)
            .ToListAsync();

        dbExercises.Should().ContainSingle();
        dbExercises[0].Id.Should().Be(_secondTestExercise.Id);
    }

    [Fact]
    public async Task ShouldNotCreateExerciseBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreateExerciseDto(
            Title: string.Empty,
            Description: string.Empty,
            CaloriesPerHour: 0,
            RequiresEquipment: false,
            Sets: 0,
            Reps: 0,
            MuscleGroupIds: Array.Empty<Guid>(),
            Attributes: null);

        var exercisesCountBefore = await Context.Exercises.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(ExercisesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var exercisesCountAfter = await Context.Exercises.CountAsync();
        exercisesCountAfter.Should().Be(exercisesCountBefore);
    }

    [Fact]
    public async Task ShouldUpdateExercise()
    {
        // Arrange
        var request = ToUpdateDto(_thirdTestExercise, _firstMuscleGroup.Id);

        // Act
        var response = await Client.PutAsJsonAsync(_updateExerciseRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ExerciseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestExercise.Id.Value);

        var dbExercise = await Context.Exercises
            .Include(x => x.MuscleGroups)
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);

        dbExercise.Should().NotBeNull();
        dbExercise!.Title.Should().Be(request.Title);
        dbExercise.Description.Should().Be(request.Description);
        dbExercise.CaloriesPerHour.Should().Be(request.CaloriesPerHour);
        dbExercise.RequiresEquipment.Should().Be(request.RequiresEquipment);
        dbExercise.Sets.Should().Be(request.Sets);
        dbExercise.Reps.Should().Be(request.Reps);
        dbExercise.MuscleGroups.Should().ContainSingle(x => x.MuscleGroupId == _firstMuscleGroup.Id);
    }

    [Fact]
    public async Task ShouldNotUpdateExerciseBecauseTitleAlreadyTaken()
    {
        // Arrange
        var request = ToUpdateDto(_fourthTestExercise, _firstMuscleGroup.Id);

        // Act
        var response = await Client.PutAsJsonAsync(_updateExerciseRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbUpdatedExercise = await Context.Exercises
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);
        dbUpdatedExercise.Should().NotBeNull();
        dbUpdatedExercise!.Title.Should().Be(_secondTestExercise.Title);

        var dbConflictingExercise = await Context.Exercises
            .FirstOrDefaultAsync(x => x.Id == _fourthTestExercise.Id);
        dbConflictingExercise.Should().NotBeNull();
        dbConflictingExercise!.Title.Should().Be(_fourthTestExercise.Title);
    }

    [Fact]
    public async Task ShouldNotUpdateExerciseBecauseExerciseNotFound()
    {
        // Arrange
        var request = ToUpdateDto(_thirdTestExercise, _firstMuscleGroup.Id);

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{ExercisesRoute}/{Guid.NewGuid()}",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldDeleteExercise()
    {
        // Act
        var response = await Client.DeleteAsync(_updateExerciseRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var dbExercise = await Context.Exercises
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);

        dbExercise.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotDeleteExerciseBecauseExerciseNotFound()
    {
        // Act
        var response = await Client.DeleteAsync($"{ExercisesRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbExercise = await Context.Exercises
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);

        dbExercise.Should().NotBeNull();
    }

    private static CreateExerciseDto ToCreateDto(Exercise exercise, MuscleGroupId muscleGroupId) =>
        new(
            exercise.Title,
            exercise.Description,
            exercise.CaloriesPerHour,
            exercise.RequiresEquipment,
            exercise.Sets,
            exercise.Reps,
            new[] { muscleGroupId.Value },
            Attributes: null);

    private static UpdateExerciseDto ToUpdateDto(Exercise exercise, MuscleGroupId muscleGroupId) =>
        new(
            exercise.Title,
            exercise.Description,
            exercise.CaloriesPerHour,
            exercise.RequiresEquipment,
            exercise.Sets,
            exercise.Reps,
            new[] { muscleGroupId.Value },
            Attributes: null);
}
