using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
        NotificationService.Clear();
        FileStorage.Clear();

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
    public async Task ShouldReturnExercisesWithMuscleGroups()
    {
        // Act
        var response = await Client.GetAsync(ExercisesRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<ExerciseDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().HaveCount(2);

        var secondExercise = responseDtos!.Single(x => x.Id == _secondTestExercise.Id.Value);
        secondExercise.MuscleGroups.Should().ContainSingle(x =>
            x.Id == _firstMuscleGroup.Id.Value && x.Name == _firstMuscleGroup.Name);

        var fourthExercise = responseDtos.Single(x => x.Id == _fourthTestExercise.Id.Value);
        fourthExercise.MuscleGroups.Should().ContainSingle(x =>
            x.Id == _secondMuscleGroup.Id.Value && x.Name == _secondMuscleGroup.Name);
    }

    [Fact]
    public async Task ShouldSearchExercisesByTitle()
    {
        // Act
        var response = await Client.GetAsync($"{ExercisesRoute}?search=second");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<ExerciseDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().ContainSingle(x => x.Id == _secondTestExercise.Id.Value);
    }

    [Fact]
    public async Task ShouldCreateExercise()
    {
        // Arrange
        var attributes = new ExerciseAttributesDto(
            Difficulty: "Intermediate",
            Equipment: "Dumbbell",
            Notes: "Keep your back straight");
        var request = ToCreateDto(_firstTestExercise, _firstMuscleGroup.Id, attributes);

        // Act
        var response = await Client.PostAsJsonAsync(ExercisesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<ExerciseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Title.Should().Be(request.Title);

        Context.ChangeTracker.Clear();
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
        dbExercise.Attributes.Difficulty.Should().Be(attributes.Difficulty);
        dbExercise.Attributes.Equipment.Should().Be(attributes.Equipment);
        dbExercise.Attributes.Notes.Should().Be(attributes.Notes);
        dbExercise.MuscleGroups.Should().ContainSingle(x => x.MuscleGroupId == _firstMuscleGroup.Id);

        NotificationService.Notifications.Should().ContainSingle(x =>
            x.ExerciseId == dbExercise.Id && x.Title == request.Title);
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
    public async Task ShouldNotCreateExerciseBecauseMuscleGroupNotFound()
    {
        // Arrange
        var missingGroupId = Guid.NewGuid();
        var request = ToCreateDto(_firstTestExercise, new MuscleGroupId(missingGroupId));
        var exercisesCountBefore = await Context.Exercises.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(ExercisesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("missingGroupIds")
            .EnumerateArray()
            .Select(x => Guid.Parse(x.GetString()!))
            .Should()
            .ContainSingle(id => id == missingGroupId);

        var exercisesCountAfter = await Context.Exercises.CountAsync();
        exercisesCountAfter.Should().Be(exercisesCountBefore);
    }

    [Fact]
    public async Task ShouldUpdateExercise()
    {
        // Arrange
        var attributes = new ExerciseAttributesDto(
            Difficulty: "Advanced",
            Equipment: "Barbell",
            Notes: "Warm up first");
        var request = ToUpdateDto(_thirdTestExercise, _firstMuscleGroup.Id, attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_updateExerciseRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ExerciseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestExercise.Id.Value);

        Context.ChangeTracker.Clear();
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
        dbExercise.Attributes.Difficulty.Should().Be(attributes.Difficulty);
        dbExercise.Attributes.Equipment.Should().Be(attributes.Equipment);
        dbExercise.Attributes.Notes.Should().Be(attributes.Notes);
        dbExercise.MuscleGroups.Should().ContainSingle(x => x.MuscleGroupId == _firstMuscleGroup.Id);
    }

    [Fact]
    public async Task ShouldUpdateExerciseAndResyncMuscleGroupLinks()
    {
        // Arrange
        var request = ToUpdateDto(_thirdTestExercise, _secondMuscleGroup.Id);

        // Act
        var response = await Client.PutAsJsonAsync(_updateExerciseRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Context.ChangeTracker.Clear();
        var dbExercise = await Context.Exercises
            .Include(x => x.MuscleGroups)
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);

        dbExercise.Should().NotBeNull();
        dbExercise!.MuscleGroups.Should().ContainSingle();
        dbExercise.MuscleGroups.Should().ContainSingle(x => x.MuscleGroupId == _secondMuscleGroup.Id);
        dbExercise.MuscleGroups.Should().NotContain(x => x.MuscleGroupId == _firstMuscleGroup.Id);

        var links = await Context.Set<ExerciseMuscleGroup>()
            .Where(x => x.ExerciseId == _secondTestExercise.Id)
            .ToListAsync();
        links.Should().ContainSingle(x => x.MuscleGroupId == _secondMuscleGroup.Id);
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
    public async Task ShouldNotUpdateExerciseBecauseMuscleGroupNotFound()
    {
        // Arrange
        var missingGroupId = Guid.NewGuid();
        var request = ToUpdateDto(_thirdTestExercise, new MuscleGroupId(missingGroupId));

        // Act
        var response = await Client.PutAsJsonAsync(_updateExerciseRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("missingGroupIds")
            .EnumerateArray()
            .Select(x => Guid.Parse(x.GetString()!))
            .Should()
            .ContainSingle(id => id == missingGroupId);

        Context.ChangeTracker.Clear();
        var dbExercise = await Context.Exercises
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);
        dbExercise.Should().NotBeNull();
        dbExercise!.Title.Should().Be(_secondTestExercise.Title);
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
    public async Task ShouldDeleteExerciseWithLinksAndImages()
    {
        // Arrange
        var image = ExerciseImagesTestData.FirstTestExerciseImage(_secondTestExercise.Id);
        await Context.ExerciseImages.AddAsync(image);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.DeleteAsync(_updateExerciseRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();

        var dbExercise = await Context.Exercises
            .FirstOrDefaultAsync(x => x.Id == _secondTestExercise.Id);
        dbExercise.Should().BeNull();

        var links = await Context.Set<ExerciseMuscleGroup>()
            .Where(x => x.ExerciseId == _secondTestExercise.Id)
            .ToListAsync();
        links.Should().BeEmpty();

        var images = await Context.ExerciseImages
            .Where(x => x.ExerciseId == _secondTestExercise.Id)
            .ToListAsync();
        images.Should().BeEmpty();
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

    private static CreateExerciseDto ToCreateDto(
        Exercise exercise,
        MuscleGroupId muscleGroupId,
        ExerciseAttributesDto? attributes = null) =>
        new(
            exercise.Title,
            exercise.Description,
            exercise.CaloriesPerHour,
            exercise.RequiresEquipment,
            exercise.Sets,
            exercise.Reps,
            new[] { muscleGroupId.Value },
            attributes);

    private static UpdateExerciseDto ToUpdateDto(
        Exercise exercise,
        MuscleGroupId muscleGroupId,
        ExerciseAttributesDto? attributes = null) =>
        new(
            exercise.Title,
            exercise.Description,
            exercise.CaloriesPerHour,
            exercise.RequiresEquipment,
            exercise.Sets,
            exercise.Reps,
            new[] { muscleGroupId.Value },
            attributes);
}
