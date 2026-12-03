namespace Domain.Workouts;

public class Workout
{
    private readonly List<WorkoutExercise> _exercises = [];

    public WorkoutId Id { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime ScheduledAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<WorkoutExercise> Exercises => _exercises;

    private Workout()
    {
        Id = WorkoutId.Empty();
        Name = string.Empty;
        Description = string.Empty;
    }

    public static Workout New(
        WorkoutId id,
        string name,
        string description,
        DateTime scheduledAt)
    {
        return new Workout
        {
            Id = id,
            Name = name,
            Description = description,
            ScheduledAt = scheduledAt,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpdateDetails(string name, string description, DateTime scheduledAt)
    {
        Name = name;
        Description = description;
        ScheduledAt = scheduledAt;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SyncExercises(IEnumerable<WorkoutExercise> exercises)
    {
        var target = exercises
            .GroupBy(x => x.ExerciseId)
            .ToDictionary(x => x.Key, x => x.First());

        _exercises.RemoveAll(link => !target.ContainsKey(link.ExerciseId));

        var existing = _exercises.ToDictionary(x => x.ExerciseId);
        foreach (var (exerciseId, link) in target)
        {
            if (existing.TryGetValue(exerciseId, out var current))
            {
                current.UpdateDetails(link.Sets, link.Reps);
                continue;
            }

            _exercises.Add(WorkoutExercise.Create(Id, exerciseId, link.Sets, link.Reps));
        }
    }
}
