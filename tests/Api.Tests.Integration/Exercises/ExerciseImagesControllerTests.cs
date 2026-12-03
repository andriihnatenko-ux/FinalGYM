using System.Net;
using System.Net.Http.Headers;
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

public class ExerciseImagesControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private const string ExercisesRoute = "exercises";

    private readonly MuscleGroup _muscleGroup;
    private readonly Exercise _exercise;

    public ExerciseImagesControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _muscleGroup = MuscleGroupsTestData.FirstTestMuscleGroup();
        _exercise = ExercisesTestData.FirstTestExercise(_muscleGroup.Id);
    }

    public async Task InitializeAsync()
    {
        NotificationService.Clear();
        FileStorage.Clear();

        await Context.MuscleGroups.AddAsync(_muscleGroup);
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
    public async Task ShouldUploadExerciseImage()
    {
        // Arrange
        using var content = CreateImageContent("photo.png");

        // Act
        var response = await Client.PostAsync(
            $"{ExercisesRoute}/{_exercise.Id.Value}/images",
            content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<ExerciseImageDto>();
        responseDto.Should().NotBeNull();
        responseDto!.OriginalName.Should().Be("photo.png");

        Context.ChangeTracker.Clear();
        var dbImage = await Context.ExerciseImages
            .FirstOrDefaultAsync(x => x.Id == new ExerciseImageId(responseDto.Id));

        dbImage.Should().NotBeNull();
        dbImage!.OriginalName.Should().Be("photo.png");
        dbImage.ExerciseId.Should().Be(_exercise.Id);

        FileStorage.SavedFiles.Should().ContainSingle(path =>
            path == $"{_exercise.Id.Value}/{responseDto.Id}.png");
    }

    [Fact]
    public async Task ShouldNotUploadExerciseImageBecauseExerciseNotFound()
    {
        // Arrange
        using var content = CreateImageContent("photo.png");
        var unknownExerciseId = Guid.NewGuid();

        // Act
        var response = await Client.PostAsync(
            $"{ExercisesRoute}/{unknownExerciseId}/images",
            content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        Context.ChangeTracker.Clear();
        var imagesCount = await Context.ExerciseImages.CountAsync();
        imagesCount.Should().Be(0);
        FileStorage.SavedFiles.Should().BeEmpty();
    }

    private static MultipartFormDataContent CreateImageContent(string fileName)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent([1, 2, 3, 4]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(fileContent, "file", fileName);

        return content;
    }
}
