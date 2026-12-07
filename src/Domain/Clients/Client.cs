using Domain.Workouts;

namespace Domain.Clients;

public class Client
{
    public ClientId Id { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public int Age { get; private set; }
    public decimal HeightCm { get; private set; }
    public decimal WeightKg { get; private set; }
    public decimal BodyFatPercentage { get; private set; }
    public string Gender { get; private set; }
    public WorkoutId? WorkoutId { get; private set; }
    public Workout? Workout { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Client()
    {
        Id = ClientId.Empty();
        FirstName = string.Empty;
        LastName = string.Empty;
        Gender = string.Empty;
    }

    public static Client New(
        ClientId id,
        string firstName,
        string lastName,
        int age,
        decimal heightCm,
        decimal weightKg,
        decimal bodyFatPercentage,
        string gender,
        Workout? workout = null)
    {
        return new Client
        {
            Id = id,
            FirstName = firstName,
            LastName = lastName,
            Age = age,
            HeightCm = heightCm,
            WeightKg = weightKg,
            BodyFatPercentage = bodyFatPercentage,
            Gender = gender,
            WorkoutId = workout?.Id,
            Workout = workout,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpdateDetails(
        string firstName,
        string lastName,
        int age,
        decimal heightCm,
        decimal weightKg,
        decimal bodyFatPercentage,
        string gender,
        Workout? workout = null)
    {
        FirstName = firstName;
        LastName = lastName;
        Age = age;
        HeightCm = heightCm;
        WeightKg = weightKg;
        BodyFatPercentage = bodyFatPercentage;
        Gender = gender;
        WorkoutId = workout?.Id;
        Workout = workout;
        UpdatedAt = DateTime.UtcNow;
    }
}
