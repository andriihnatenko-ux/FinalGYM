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

namespace Api.Tests.Integration.MuscleGroups;

public class MuscleGroupsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private const string MuscleGroupsRoute = "muscle-groups";

    private readonly MuscleGroup _testMuscleGroup;
    private readonly MuscleGroup _secondMuscleGroup;
    private readonly Exercise _exercise;
    private readonly string _testMuscleGroupRoute;

    public MuscleGroupsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _testMuscleGroup = MuscleGroupsTestData.FirstTestMuscleGroup();
        _secondMuscleGroup = MuscleGroupsTestData.SecondTestMuscleGroup();
        _exercise = ExercisesTestData.FirstTestExercise(_testMuscleGroup.Id);

        _testMuscleGroupRoute = $"{MuscleGroupsRoute}/{_testMuscleGroup.Id.Value}";
    }

    public async Task InitializeAsync()
    {
        NotificationService.Clear();
        FileStorage.Clear();

        await Context.MuscleGroups.AddRangeAsync(_testMuscleGroup, _secondMuscleGroup);
        await Context.SaveChangesAsync();

        await Context.Exercises.AddAsync(_exercise);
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
    public async Task ShouldCreateMuscleGroup()
    {
        // Arrange
        var request = new CreateMuscleGroupDto("Triceps");

        // Act
        var response = await Client.PostAsJsonAsync(MuscleGroupsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<MuscleGroupDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Name.Should().Be(request.Name);

        var dbMuscleGroup = await Context.MuscleGroups
            .FirstOrDefaultAsync(x => x.Id == new MuscleGroupId(responseDto.Id));

        dbMuscleGroup.Should().NotBeNull();
        dbMuscleGroup!.Name.Should().Be(request.Name);
    }

    [Fact]
    public async Task ShouldNotCreateMuscleGroupBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = new CreateMuscleGroupDto(_testMuscleGroup.Name);

        // Act
        var response = await Client.PostAsJsonAsync(MuscleGroupsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbMuscleGroups = await Context.MuscleGroups
            .Where(x => x.Name == _testMuscleGroup.Name)
            .ToListAsync();

        dbMuscleGroups.Should().ContainSingle();
    }

    [Fact]
    public async Task ShouldNotCreateMuscleGroupBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreateMuscleGroupDto("ab");
        var countBefore = await Context.MuscleGroups.CountAsync();

        // Act
        var response = await Client.PostAsJsonAsync(MuscleGroupsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var countAfter = await Context.MuscleGroups.CountAsync();
        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task ShouldReturnMuscleGroups()
    {
        // Act
        var response = await Client.GetAsync(MuscleGroupsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<MuscleGroupDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().HaveCount(2);
        responseDtos!.Should().Contain(x => x.Id == _testMuscleGroup.Id.Value);
        responseDtos.Should().Contain(x => x.Id == _secondMuscleGroup.Id.Value);
    }

    [Fact]
    public async Task ShouldSearchMuscleGroupsByName()
    {
        // Act
        var response = await Client.GetAsync($"{MuscleGroupsRoute}?search=che");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<MuscleGroupDto>>();
        responseDtos.Should().NotBeNull();
        responseDtos.Should().ContainSingle(x => x.Id == _testMuscleGroup.Id.Value);
    }

    [Fact]
    public async Task ShouldReturnMuscleGroup()
    {
        // Act
        var response = await Client.GetAsync(_testMuscleGroupRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<MuscleGroupDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_testMuscleGroup.Id.Value);
        responseDto.Name.Should().Be(_testMuscleGroup.Name);
    }

    [Fact]
    public async Task ShouldNotReturnMuscleGroupBecauseItDoesNotExist()
    {
        // Act
        var response = await Client.GetAsync($"{MuscleGroupsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldUpdateMuscleGroup()
    {
        // Arrange
        var request = new UpdateMuscleGroupDto("Upper chest");

        // Act
        var response = await Client.PutAsJsonAsync(_testMuscleGroupRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<MuscleGroupDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Name.Should().Be(request.Name);

        Context.ChangeTracker.Clear();
        var dbMuscleGroup = await Context.MuscleGroups
            .FirstOrDefaultAsync(x => x.Id == _testMuscleGroup.Id);
        dbMuscleGroup.Should().NotBeNull();
        dbMuscleGroup!.Name.Should().Be(request.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateMuscleGroupBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = new UpdateMuscleGroupDto(_secondMuscleGroup.Name);

        // Act
        var response = await Client.PutAsJsonAsync(_testMuscleGroupRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        Context.ChangeTracker.Clear();
        var dbMuscleGroup = await Context.MuscleGroups
            .FirstOrDefaultAsync(x => x.Id == _testMuscleGroup.Id);
        dbMuscleGroup.Should().NotBeNull();
        dbMuscleGroup!.Name.Should().Be(_testMuscleGroup.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateMuscleGroupBecauseItDoesNotExist()
    {
        // Arrange
        var request = new UpdateMuscleGroupDto("Upper chest");

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{MuscleGroupsRoute}/{Guid.NewGuid()}",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateMuscleGroupBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new UpdateMuscleGroupDto("ab");

        // Act
        var response = await Client.PutAsJsonAsync(_testMuscleGroupRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldDeleteMuscleGroup()
    {
        // Act
        var response = await Client.DeleteAsync(
            $"{MuscleGroupsRoute}/{_secondMuscleGroup.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();
        var dbMuscleGroup = await Context.MuscleGroups
            .FirstOrDefaultAsync(x => x.Id == _secondMuscleGroup.Id);
        dbMuscleGroup.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotDeleteMuscleGroupBecauseItIsInUse()
    {
        // Act
        var response = await Client.DeleteAsync(_testMuscleGroupRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        Context.ChangeTracker.Clear();
        var dbMuscleGroup = await Context.MuscleGroups
            .FirstOrDefaultAsync(x => x.Id == _testMuscleGroup.Id);
        dbMuscleGroup.Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldNotDeleteMuscleGroupBecauseItDoesNotExist()
    {
        // Act
        var response = await Client.DeleteAsync($"{MuscleGroupsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
