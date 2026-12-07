using Domain.Clients;
using Domain.Workouts;

namespace Tests.Data.Clients;

public static class ClientsTestData
{
    public static Client FirstTestClient(Workout? workout = null) =>
        Create(
            "John",
            "Doe",
            age: 30,
            heightCm: 180.5m,
            weightKg: 82.4m,
            bodyFatPercentage: 18.5m,
            Genders.Male,
            workout);

    public static Client SecondTestClient(Workout? workout = null) =>
        Create(
            "Jane",
            "Smith",
            age: 28,
            heightCm: 168.2m,
            weightKg: 60.1m,
            bodyFatPercentage: 22.3m,
            Genders.Female,
            workout);

    private static Client Create(
        string firstName,
        string lastName,
        int age,
        decimal heightCm,
        decimal weightKg,
        decimal bodyFatPercentage,
        string gender,
        Workout? workout)
    {
        return Client.New(
            ClientId.New(),
            firstName,
            lastName,
            age,
            heightCm,
            weightKg,
            bodyFatPercentage,
            gender,
            workout);
    }
}
