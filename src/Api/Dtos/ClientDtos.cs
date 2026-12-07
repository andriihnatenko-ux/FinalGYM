using System.ComponentModel.DataAnnotations;
using Domain.Clients;

namespace Api.Dtos;

public record ClientDto(
    Guid Id,
    string FirstName,
    string LastName,
    int Age,
    decimal HeightCm,
    decimal WeightKg,
    decimal BodyFatPercentage,
    string Gender,
    Guid? WorkoutId,
    string? WorkoutName,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static ClientDto FromDomainModel(Client client) =>
        new(
            client.Id.Value,
            client.FirstName,
            client.LastName,
            client.Age,
            client.HeightCm,
            client.WeightKg,
            client.BodyFatPercentage,
            client.Gender,
            client.WorkoutId?.Value,
            client.Workout?.Name,
            client.CreatedAt,
            client.UpdatedAt);
}

public record CreateClientDto(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Range(1, 120)] int Age,
    [Range(typeof(decimal), "50", "300")] decimal HeightCm,
    [Range(typeof(decimal), "20", "500")] decimal WeightKg,
    [Range(typeof(decimal), "0", "100")] decimal BodyFatPercentage,
    [Required, MaxLength(20)] string Gender,
    Guid? WorkoutId);

public record UpdateClientDto(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Range(1, 120)] int Age,
    [Range(typeof(decimal), "50", "300")] decimal HeightCm,
    [Range(typeof(decimal), "20", "500")] decimal WeightKg,
    [Range(typeof(decimal), "0", "100")] decimal BodyFatPercentage,
    [Required, MaxLength(20)] string Gender,
    Guid? WorkoutId);
