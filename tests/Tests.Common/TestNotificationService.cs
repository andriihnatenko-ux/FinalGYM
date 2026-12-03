using Application.Common.Interfaces;
using Domain.Exercises;

namespace Tests.Common;

public class TestNotificationService : INotificationService
{
    private readonly List<Notification> _notifications = [];

    public IReadOnlyList<Notification> Notifications => _notifications;

    public Task NotifyExerciseCreatedAsync(
        ExerciseId exerciseId,
        string title,
        CancellationToken cancellationToken)
    {
        _notifications.Add(new Notification(exerciseId, title));

        return Task.CompletedTask;
    }

    public void Clear()
    {
        _notifications.Clear();
    }

    public sealed record Notification(ExerciseId ExerciseId, string Title);
}
