using Application.Workouts.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class WorkoutErrorFactory
{
    public static ObjectResult ToObjectResult(this WorkoutException error)
    {
        return error switch
        {
            WorkoutAlreadyExistsException => new ObjectResult(error.Message)
            {
                StatusCode = StatusCodes.Status409Conflict
            },
            WorkoutNotFoundException => new ObjectResult(error.Message)
            {
                StatusCode = StatusCodes.Status404NotFound
            },
            WorkoutExercisesNotFoundException exercisesNotFound => new ObjectResult(new
            {
                message = exercisesNotFound.Message,
                missingExerciseIds = exercisesNotFound.MissingExerciseIds.Select(id => id.Value)
            })
            {
                StatusCode = StatusCodes.Status404NotFound
            },
            WorkoutUnhandledException => new ObjectResult(error.Message)
            {
                StatusCode = StatusCodes.Status500InternalServerError
            },
            _ => throw new NotImplementedException("Workout error handler is not implemented.")
        };
    }
}
