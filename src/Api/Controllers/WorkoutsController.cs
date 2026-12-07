using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.Workouts.Commands;
using Domain.Workouts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("workouts")]
[ApiController]
public class WorkoutsController(ISender sender, IWorkoutQueries workoutQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkoutDto>>> GetWorkouts(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var workouts = await workoutQueries.GetAll(search, cancellationToken);
        return Ok(workouts.Select(WorkoutDto.FromDomainModel).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkoutDto>> GetWorkout(
        Guid id,
        CancellationToken cancellationToken)
    {
        var workoutOption = await workoutQueries.GetById(new WorkoutId(id), cancellationToken);
        return workoutOption.Match<ActionResult<WorkoutDto>>(
            workout => WorkoutDto.FromDomainModel(workout),
            () => NotFound());
    }

    [HttpPost]
    public async Task<ActionResult<WorkoutDto>> CreateWorkout(
        [FromBody] CreateWorkoutDto request,
        CancellationToken cancellationToken)
    {
        var command = new CreateWorkoutCommand
        {
            Name = request.Name,
            Description = request.Description,
            ScheduledAt = request.ScheduledAt,
            Exercises = request.Exercises
                .Select(x => new WorkoutExerciseInput(x.ExerciseId, x.Sets, x.Reps))
                .ToList()
        };

        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<WorkoutDto>>(
            workout =>
            {
                var dto = WorkoutDto.FromDomainModel(workout);
                return CreatedAtAction(nameof(GetWorkout), new { id = dto.Id }, dto);
            },
            error => error.ToObjectResult());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<WorkoutDto>> UpdateWorkout(
        Guid id,
        [FromBody] UpdateWorkoutDto request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateWorkoutCommand
        {
            Id = id,
            Name = request.Name,
            Description = request.Description,
            ScheduledAt = request.ScheduledAt,
            Exercises = request.Exercises
                .Select(x => new WorkoutExerciseInput(x.ExerciseId, x.Sets, x.Reps))
                .ToList()
        };

        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<WorkoutDto>>(
            workout => WorkoutDto.FromDomainModel(workout),
            error => error.ToObjectResult());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteWorkout(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteWorkoutCommand { Id = id };
        var result = await sender.Send(command, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }
}
