using Application.Common.Interfaces;
using Domain.Exercises;

namespace Tests.Common;

public class TestFileStorage : IFileStorage
{
    private readonly List<string> _savedFiles = [];

    public IReadOnlyList<string> SavedFiles => _savedFiles;

    public Task<string> SaveAsync(
        ExerciseId exerciseId,
        ExerciseImageId imageId,
        string extension,
        Stream content,
        CancellationToken cancellationToken)
    {
        var path = $"{exerciseId.Value}/{imageId.Value}{extension}";
        _savedFiles.Add(path);

        return Task.FromResult(path);
    }

    public void Clear()
    {
        _savedFiles.Clear();
    }
}
