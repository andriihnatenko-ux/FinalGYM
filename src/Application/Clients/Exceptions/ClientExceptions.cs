using Domain.Clients;
using Domain.Workouts;

namespace Application.Clients.Exceptions;

public abstract class ClientException(
    ClientId clientId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public ClientId ClientId { get; } = clientId;
}

public class ClientNotFoundException(ClientId clientId)
    : ClientException(clientId, $"Client not found under id {clientId}");

public class ClientWorkoutNotFoundException(ClientId clientId, WorkoutId workoutId)
    : ClientException(clientId, $"Workout not found under id {workoutId}")
{
    public WorkoutId WorkoutId { get; } = workoutId;
}

public class ClientUnhandledException(ClientId clientId, Exception? innerException = null)
    : ClientException(
        clientId,
        $"Unhandled exception under client {clientId}",
        innerException);
