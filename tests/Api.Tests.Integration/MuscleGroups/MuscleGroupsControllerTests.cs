using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.MuscleGroups;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.MuscleGroups;
using Xunit;

namespace Api.Tests.Integration.MuscleGroups;

public class MuscleGroupsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private const string MuscleGroupsRoute = "muscle-groups";

    private readonly MuscleGroup _testMuscleGroup;

    public MuscleGroupsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _testMuscleGroup = MuscleGroupsTestData.FirstTestMuscleGroup();
    }

    public async Task InitializeAsync()
    {
        NotificationService.Clear();
        FileStorage.Clear();

        await Context.MuscleGroups.AddAsync(_testMuscleGroup);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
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
    public async Task ShouldReturnMuscleGroup()
    {
        // Act
        var response = await Client.GetAsync($"{MuscleGroupsRoute}/{_testMuscleGroup.Id.Value}");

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
}
