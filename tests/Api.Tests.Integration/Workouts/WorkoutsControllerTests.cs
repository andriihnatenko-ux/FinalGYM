using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Dtos;
using Domain.Exercises;
using Domain.MuscleGroups;
using Domain.Workouts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Exercises;
using Tests.Data.MuscleGroups;
using Tests.Data.Workouts;
using Xunit;

namespace Api.Tests.Integration.Workouts;

public class WorkoutsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private const string WorkoutsRoute = "workouts";

    private readonly MuscleGroup _muscleGroup;
    private readonly Exercise _firstExercise;
    private readonly Exercise _secondExercise;
    private readonly Workout _firstWorkout;
    private readonly Workout _secondWorkout;
    private readonly string _firstWorkoutRoute;

    public WorkoutsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _muscleGroup = MuscleGroupsTestData.FirstTestMuscleGroup();
        _firstExercise = ExercisesTestData.FirstTestExercise(_muscleGroup.Id);
        _secondExercise = ExercisesTestData.SecondTestExercise(_muscleGroup.Id);

        _firstWorkout = WorkoutsTestData.FirstTestWorkout(_firstExercise.Id);
        _secondWorkout = WorkoutsTestData.SecondTestWorkout(_secondExercise.Id);

        _firstWorkoutRoute = $"{WorkoutsRoute}/{_firstWorkout.Id}";
    }

    public async Task InitializeAsync()
    {
        NotificationService.Clear();
        FileStorage.Clear();

        await Context.MuscleGroups.AddAsync(_muscleGroup);
        await Context.SaveChangesAsync();

        await Context.Exercises.AddRangeAsync(_firstExercise, _secondExercise);
        await Context.SaveChangesAsync();

        await Context.Workouts.AddRangeAsync(_firstWorkout, _secondWorkout);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.Workouts.RemoveRange(await Context.Workouts.ToListAsync());
        await Context.SaveChangesAsync();

        Context.Exercises.RemoveRange(await Context.Exercises.ToListAsync());
        await Context.SaveChangesAsync();

        Context.MuscleGroups.RemoveRange(await Context.MuscleGroups.ToListAsync());
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldCreateWorkout()
    {
        // Arrange
        var scheduledAt = DateTime.UtcNow.AddDays(2);
        var request = new CreateWorkoutDto(
            Name: "Full body session",
            Description: "A full body training session",
            ScheduledAt: scheduledAt,
            Exercises: [new WorkoutExerciseInputDto(_firstExercise.Id.Value, 4, 8)]);

        // Act
        var response = await Client.PostAsJsonAsync(WorkoutsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<WorkoutDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Name.Should().Be(request.Name);
        responseDto.Exercises.Should().ContainSingle(x =>
            x.ExerciseId == _firstExercise.Id.Value &&
            x.ExerciseTitle == _firstExercise.Title &&
            x.Sets == 4 &&
            x.Reps == 8);

        Context.ChangeTracker.Clear();
        var dbWorkout = await Context.Workouts
            .Include(x => x.Exercises)
            .FirstOrDefaultAsync(x => x.Id == new WorkoutId(responseDto.Id));

        dbWorkout.Should().NotBeNull();
        dbWorkout!.Name.Should().Be(request.Name);
        dbWorkout.Description.Should().Be(request.Description);
        dbWorkout.Exercises.Should().ContainSingle(x =>
            x.ExerciseId == _firstExercise.Id && x.Sets == 4 && x.Reps == 8);
    }

    [Fact]
    public async Task ShouldNotCreateWorkoutBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = ToCreateDto(_firstWorkout, (_firstExercise.Id, 3, 10));
        var countBefore = await Context.Workouts.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(WorkoutsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var countAfter = await Context.Workouts.CountAsync();
        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task ShouldNotCreateWorkoutBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreateWorkoutDto(
            Name: string.Empty,
            Description: string.Empty,
            ScheduledAt: default,
            Exercises: []);

        var countBefore = await Context.Workouts.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(WorkoutsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var countAfter = await Context.Workouts.CountAsync();
        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task ShouldNotCreateWorkoutBecauseExerciseNotFound()
    {
        // Arrange
        var missingExerciseId = Guid.NewGuid();
        var request = new CreateWorkoutDto(
            Name: "Workout with missing exercise",
            Description: "A workout that references a missing exercise",
            ScheduledAt: DateTime.UtcNow.AddDays(1),
            Exercises: [new WorkoutExerciseInputDto(missingExerciseId, 3, 10)]);

        // Act
        var response = await Client.PostAsJsonAsync(WorkoutsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("missingExerciseIds")
            .EnumerateArray()
            .Select(x => Guid.Parse(x.GetString()!))
            .Should()
            .ContainSingle(id => id == missingExerciseId);
    }

    [Fact]
    public async Task ShouldReturnWorkouts()
    {
        // Act
        var response = await Client.GetAsync(WorkoutsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<WorkoutDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().HaveCount(2);

        var firstWorkout = responseDtos!.Single(x => x.Id == _firstWorkout.Id.Value);
        firstWorkout.Exercises.Should().ContainSingle(x =>
            x.ExerciseId == _firstExercise.Id.Value && x.ExerciseTitle == _firstExercise.Title);
    }

    [Fact]
    public async Task ShouldSearchWorkoutsByName()
    {
        // Act
        var response = await Client.GetAsync($"{WorkoutsRoute}?search=First");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<WorkoutDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().ContainSingle(x => x.Id == _firstWorkout.Id.Value);
    }

    [Fact]
    public async Task ShouldReturnWorkout()
    {
        // Act
        var response = await Client.GetAsync(_firstWorkoutRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<WorkoutDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_firstWorkout.Id.Value);
        responseDto.Name.Should().Be(_firstWorkout.Name);
        responseDto.Exercises.Should().ContainSingle(x =>
            x.ExerciseId == _firstExercise.Id.Value && x.Sets == 3 && x.Reps == 10);
    }

    [Fact]
    public async Task ShouldNotReturnWorkoutBecauseItDoesNotExist()
    {
        // Act
        var response = await Client.GetAsync($"{WorkoutsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldUpdateWorkoutAndResyncExercises()
    {
        // Arrange
        var request = new UpdateWorkoutDto(
            Name: "Updated workout",
            Description: "An updated workout",
            ScheduledAt: DateTime.UtcNow.AddDays(3),
            Exercises: [new WorkoutExerciseInputDto(_secondExercise.Id.Value, 5, 15)]);

        // Act
        var response = await Client.PutAsJsonAsync(_firstWorkoutRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Context.ChangeTracker.Clear();
        var dbWorkout = await Context.Workouts
            .Include(x => x.Exercises)
            .FirstOrDefaultAsync(x => x.Id == _firstWorkout.Id);

        dbWorkout.Should().NotBeNull();
        dbWorkout!.Name.Should().Be(request.Name);
        dbWorkout.Description.Should().Be(request.Description);
        dbWorkout.Exercises.Should().ContainSingle(x =>
            x.ExerciseId == _secondExercise.Id && x.Sets == 5 && x.Reps == 15);
        dbWorkout.Exercises.Should().NotContain(x => x.ExerciseId == _firstExercise.Id);
    }

    [Fact]
    public async Task ShouldNotUpdateWorkoutBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = ToUpdateDto(_secondWorkout, (_firstExercise.Id, 3, 10));

        // Act
        var response = await Client.PutAsJsonAsync(_firstWorkoutRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        Context.ChangeTracker.Clear();
        var dbWorkout = await Context.Workouts
            .FirstOrDefaultAsync(x => x.Id == _firstWorkout.Id);
        dbWorkout.Should().NotBeNull();
        dbWorkout!.Name.Should().Be(_firstWorkout.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateWorkoutBecauseWorkoutNotFound()
    {
        // Arrange
        var request = ToUpdateDto(_firstWorkout, (_firstExercise.Id, 3, 10));

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{WorkoutsRoute}/{Guid.NewGuid()}",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateWorkoutBecauseExerciseNotFound()
    {
        // Arrange
        var missingExerciseId = Guid.NewGuid();
        var request = new UpdateWorkoutDto(
            Name: "Updated workout",
            Description: "An updated workout",
            ScheduledAt: DateTime.UtcNow.AddDays(3),
            Exercises: [new WorkoutExerciseInputDto(missingExerciseId, 3, 10)]);

        // Act
        var response = await Client.PutAsJsonAsync(_firstWorkoutRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("missingExerciseIds")
            .EnumerateArray()
            .Select(x => Guid.Parse(x.GetString()!))
            .Should()
            .ContainSingle(id => id == missingExerciseId);
    }

    [Fact]
    public async Task ShouldDeleteWorkout()
    {
        // Act
        var response = await Client.DeleteAsync(_firstWorkoutRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();
        var dbWorkout = await Context.Workouts
            .FirstOrDefaultAsync(x => x.Id == _firstWorkout.Id);
        dbWorkout.Should().BeNull();

        var links = await Context.WorkoutExercises
            .Where(x => x.WorkoutId == _firstWorkout.Id)
            .ToListAsync();
        links.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotDeleteWorkoutBecauseWorkoutNotFound()
    {
        // Act
        var response = await Client.DeleteAsync($"{WorkoutsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        Context.ChangeTracker.Clear();
        var dbWorkout = await Context.Workouts
            .FirstOrDefaultAsync(x => x.Id == _firstWorkout.Id);
        dbWorkout.Should().NotBeNull();
    }

    private static CreateWorkoutDto ToCreateDto(
        Workout workout,
        (ExerciseId ExerciseId, int Sets, int Reps) exercise) =>
        new(
            workout.Name,
            workout.Description,
            workout.ScheduledAt,
            [new WorkoutExerciseInputDto(exercise.ExerciseId.Value, exercise.Sets, exercise.Reps)]);

    private static UpdateWorkoutDto ToUpdateDto(
        Workout workout,
        (ExerciseId ExerciseId, int Sets, int Reps) exercise) =>
        new(
            workout.Name,
            workout.Description,
            workout.ScheduledAt,
            [new WorkoutExerciseInputDto(exercise.ExerciseId.Value, exercise.Sets, exercise.Reps)]);
}
