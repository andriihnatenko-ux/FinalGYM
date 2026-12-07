using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Dtos;
using Domain.Clients;
using Domain.Exercises;
using Domain.MuscleGroups;
using Domain.Workouts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Clients;
using Tests.Data.Exercises;
using Tests.Data.MuscleGroups;
using Tests.Data.Workouts;
using Xunit;

namespace Api.Tests.Integration.Clients;

public class ClientsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private const string ClientsRoute = "clients";
    private const string WorkoutsRoute = "workouts";

    private readonly MuscleGroup _muscleGroup;
    private readonly Exercise _exercise;
    private readonly Workout _workout;
    private readonly Client _firstClient;
    private readonly Client _secondClient;
    private readonly string _firstClientRoute;

    public ClientsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _muscleGroup = MuscleGroupsTestData.FirstTestMuscleGroup();
        _exercise = ExercisesTestData.FirstTestExercise(_muscleGroup.Id);
        _workout = WorkoutsTestData.FirstTestWorkout(_exercise.Id);

        _firstClient = ClientsTestData.FirstTestClient();
        _secondClient = ClientsTestData.SecondTestClient(_workout);

        _firstClientRoute = $"{ClientsRoute}/{_firstClient.Id}";
    }

    public async Task InitializeAsync()
    {
        NotificationService.Clear();
        FileStorage.Clear();

        await Context.MuscleGroups.AddAsync(_muscleGroup);
        await Context.SaveChangesAsync();

        await Context.Exercises.AddAsync(_exercise);
        await Context.SaveChangesAsync();

        await Context.Workouts.AddAsync(_workout);
        await Context.SaveChangesAsync();

        await Context.Clients.AddRangeAsync(_firstClient, _secondClient);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.Clients.RemoveRange(await Context.Clients.ToListAsync());
        await Context.SaveChangesAsync();

        Context.Workouts.RemoveRange(await Context.Workouts.ToListAsync());
        await Context.SaveChangesAsync();

        Context.Exercises.RemoveRange(await Context.Exercises.ToListAsync());
        await Context.SaveChangesAsync();

        Context.MuscleGroups.RemoveRange(await Context.MuscleGroups.ToListAsync());
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldCreateClientWithoutWorkout()
    {
        // Arrange
        var request = new CreateClientDto(
            FirstName: "Alice",
            LastName: "Johnson",
            Age: 31,
            HeightCm: 170.5m,
            WeightKg: 65.2m,
            BodyFatPercentage: 20.1m,
            Gender: Genders.Female,
            WorkoutId: null);

        // Act
        var response = await Client.PostAsJsonAsync(ClientsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<ClientDto>();
        responseDto.Should().NotBeNull();
        responseDto!.FirstName.Should().Be(request.FirstName);
        responseDto.LastName.Should().Be(request.LastName);
        responseDto.Age.Should().Be(request.Age);
        responseDto.HeightCm.Should().Be(request.HeightCm);
        responseDto.WeightKg.Should().Be(request.WeightKg);
        responseDto.BodyFatPercentage.Should().Be(request.BodyFatPercentage);
        responseDto.Gender.Should().Be(request.Gender);
        responseDto.WorkoutId.Should().BeNull();
        responseDto.WorkoutName.Should().BeNull();

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .FirstOrDefaultAsync(x => x.Id == new ClientId(responseDto.Id));

        dbClient.Should().NotBeNull();
        dbClient!.FirstName.Should().Be(request.FirstName);
        dbClient.WorkoutId.Should().BeNull();
    }

    [Fact]
    public async Task ShouldCreateClientWithWorkout()
    {
        // Arrange
        var request = new CreateClientDto(
            FirstName: "Mark",
            LastName: "Brown",
            Age: 35,
            HeightCm: 185.0m,
            WeightKg: 90.0m,
            BodyFatPercentage: 17.5m,
            Gender: Genders.Male,
            WorkoutId: _workout.Id.Value);

        // Act
        var response = await Client.PostAsJsonAsync(ClientsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<ClientDto>();
        responseDto.Should().NotBeNull();
        responseDto!.WorkoutId.Should().Be(_workout.Id.Value);
        responseDto.WorkoutName.Should().Be(_workout.Name);

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .Include(x => x.Workout)
            .FirstOrDefaultAsync(x => x.Id == new ClientId(responseDto.Id));

        dbClient.Should().NotBeNull();
        dbClient!.WorkoutId.Should().Be(_workout.Id);
        dbClient.Workout.Should().NotBeNull();
        dbClient.Workout!.Name.Should().Be(_workout.Name);
    }

    [Fact]
    public async Task ShouldNotCreateClientBecauseWorkoutNotFound()
    {
        // Arrange
        var missingWorkoutId = Guid.NewGuid();
        var request = new CreateClientDto(
            FirstName: "Alice",
            LastName: "Johnson",
            Age: 31,
            HeightCm: 170.5m,
            WeightKg: 65.2m,
            BodyFatPercentage: 20.1m,
            Gender: Genders.Female,
            WorkoutId: missingWorkoutId);

        var countBefore = await Context.Clients.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(ClientsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("workoutId")
            .GetGuid()
            .Should()
            .Be(missingWorkoutId);

        var countAfter = await Context.Clients.CountAsync();
        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task ShouldNotCreateClientBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreateClientDto(
            FirstName: string.Empty,
            LastName: string.Empty,
            Age: 0,
            HeightCm: 0m,
            WeightKg: 0m,
            BodyFatPercentage: 0m,
            Gender: string.Empty,
            WorkoutId: null);

        var countBefore = await Context.Clients.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(ClientsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var countAfter = await Context.Clients.CountAsync();
        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task ShouldReturnClients()
    {
        // Act
        var response = await Client.GetAsync(ClientsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<ClientDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().HaveCount(2);

        var linkedClient = responseDtos!.Single(x => x.Id == _secondClient.Id.Value);
        linkedClient.WorkoutId.Should().Be(_workout.Id.Value);
        linkedClient.WorkoutName.Should().Be(_workout.Name);
    }

    [Fact]
    public async Task ShouldSearchClientsByName()
    {
        // Act
        var response = await Client.GetAsync($"{ClientsRoute}?search=doe");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<ClientDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().ContainSingle(x => x.Id == _firstClient.Id.Value);
    }

    [Fact]
    public async Task ShouldReturnClient()
    {
        // Act
        var response = await Client.GetAsync(_firstClientRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ClientDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_firstClient.Id.Value);
        responseDto.FirstName.Should().Be(_firstClient.FirstName);
        responseDto.LastName.Should().Be(_firstClient.LastName);
        responseDto.Age.Should().Be(_firstClient.Age);
    }

    [Fact]
    public async Task ShouldNotReturnClientBecauseItDoesNotExist()
    {
        // Act
        var response = await Client.GetAsync($"{ClientsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldUpdateClientAndAssignWorkout()
    {
        // Arrange
        var request = new UpdateClientDto(
            FirstName: "John",
            LastName: "Doe",
            Age: 31,
            HeightCm: 181.0m,
            WeightKg: 80.5m,
            BodyFatPercentage: 17.2m,
            Gender: Genders.Male,
            WorkoutId: _workout.Id.Value);

        // Act
        var response = await Client.PutAsJsonAsync(_firstClientRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ClientDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Age.Should().Be(request.Age);
        responseDto.HeightCm.Should().Be(request.HeightCm);
        responseDto.WorkoutId.Should().Be(_workout.Id.Value);
        responseDto.WorkoutName.Should().Be(_workout.Name);

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .Include(x => x.Workout)
            .FirstOrDefaultAsync(x => x.Id == _firstClient.Id);

        dbClient.Should().NotBeNull();
        dbClient!.Age.Should().Be(request.Age);
        dbClient.HeightCm.Should().Be(request.HeightCm);
        dbClient.WorkoutId.Should().Be(_workout.Id);
    }

    [Fact]
    public async Task ShouldUpdateClientAndRemoveWorkout()
    {
        // Arrange
        var request = new UpdateClientDto(
            FirstName: _secondClient.FirstName,
            LastName: _secondClient.LastName,
            Age: _secondClient.Age,
            HeightCm: _secondClient.HeightCm,
            WeightKg: _secondClient.WeightKg,
            BodyFatPercentage: _secondClient.BodyFatPercentage,
            Gender: _secondClient.Gender,
            WorkoutId: null);

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{ClientsRoute}/{_secondClient.Id}",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ClientDto>();
        responseDto.Should().NotBeNull();
        responseDto!.WorkoutId.Should().BeNull();
        responseDto.WorkoutName.Should().BeNull();

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .FirstOrDefaultAsync(x => x.Id == _secondClient.Id);
        dbClient.Should().NotBeNull();
        dbClient!.WorkoutId.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotUpdateClientBecauseClientNotFound()
    {
        // Arrange
        var request = new UpdateClientDto(
            FirstName: "John",
            LastName: "Doe",
            Age: 31,
            HeightCm: 181.0m,
            WeightKg: 80.5m,
            BodyFatPercentage: 17.2m,
            Gender: Genders.Male,
            WorkoutId: null);

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{ClientsRoute}/{Guid.NewGuid()}",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateClientBecauseWorkoutNotFound()
    {
        // Arrange
        var missingWorkoutId = Guid.NewGuid();
        var request = new UpdateClientDto(
            FirstName: "John",
            LastName: "Doe",
            Age: 31,
            HeightCm: 181.0m,
            WeightKg: 80.5m,
            BodyFatPercentage: 17.2m,
            Gender: Genders.Male,
            WorkoutId: missingWorkoutId);

        // Act
        var response = await Client.PutAsJsonAsync(_firstClientRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("workoutId")
            .GetGuid()
            .Should()
            .Be(missingWorkoutId);

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .FirstOrDefaultAsync(x => x.Id == _firstClient.Id);
        dbClient.Should().NotBeNull();
        dbClient!.Age.Should().Be(_firstClient.Age);
    }

    [Fact]
    public async Task ShouldDeleteClient()
    {
        // Act
        var response = await Client.DeleteAsync(_firstClientRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .FirstOrDefaultAsync(x => x.Id == _firstClient.Id);
        dbClient.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotDeleteClientBecauseClientNotFound()
    {
        // Act
        var response = await Client.DeleteAsync($"{ClientsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .FirstOrDefaultAsync(x => x.Id == _firstClient.Id);
        dbClient.Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldClearClientWorkoutWhenWorkoutIsDeleted()
    {
        // Act
        var deleteResponse = await Client.DeleteAsync($"{WorkoutsRoute}/{_workout.Id}");
        var getResponse = await Client.GetAsync($"{ClientsRoute}/{_secondClient.Id}");

        // Assert
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await getResponse.Content.ReadFromJsonAsync<ClientDto>();
        responseDto.Should().NotBeNull();
        responseDto!.WorkoutId.Should().BeNull();
        responseDto.WorkoutName.Should().BeNull();

        Context.ChangeTracker.Clear();
        var dbClient = await Context.Clients
            .FirstOrDefaultAsync(x => x.Id == _secondClient.Id);
        dbClient.Should().NotBeNull();
        dbClient!.WorkoutId.Should().BeNull();
    }
}
