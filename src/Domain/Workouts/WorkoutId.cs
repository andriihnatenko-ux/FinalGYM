namespace Domain.Workouts;

public record WorkoutId(Guid Value)
{
    public static WorkoutId Empty() => new(Guid.Empty);

    public static WorkoutId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
