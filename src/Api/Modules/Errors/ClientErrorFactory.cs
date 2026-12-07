using Application.Clients.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class ClientErrorFactory
{
    public static ObjectResult ToObjectResult(this ClientException error)
    {
        return error switch
        {
            ClientNotFoundException => new ObjectResult(error.Message)
            {
                StatusCode = StatusCodes.Status404NotFound
            },
            ClientWorkoutNotFoundException workoutNotFound => new ObjectResult(new
            {
                message = workoutNotFound.Message,
                workoutId = workoutNotFound.WorkoutId.Value
            })
            {
                StatusCode = StatusCodes.Status404NotFound
            },
            ClientUnhandledException => new ObjectResult(error.Message)
            {
                StatusCode = StatusCodes.Status500InternalServerError
            },
            _ => throw new NotImplementedException("Client error handler is not implemented.")
        };
    }
}
