using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.MuscleGroups.Commands;
using Domain.MuscleGroups;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("muscle-groups")]
[ApiController]
public class MuscleGroupsController(ISender sender, IMuscleGroupQueries muscleGroupQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MuscleGroupDto>>> GetMuscleGroups(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var muscleGroups = await muscleGroupQueries.GetAll(search, cancellationToken);
        return Ok(muscleGroups.Select(MuscleGroupDto.FromDomainModel).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MuscleGroupDto>> GetMuscleGroup(Guid id, CancellationToken cancellationToken)
    {
        var muscleGroupOption = await muscleGroupQueries.GetById(new MuscleGroupId(id), cancellationToken);
        return muscleGroupOption.Match<ActionResult<MuscleGroupDto>>(
            muscleGroup => MuscleGroupDto.FromDomainModel(muscleGroup),
            () => NotFound());
    }

    [HttpPost]
    public async Task<ActionResult<MuscleGroupDto>> CreateMuscleGroup(
        [FromBody] CreateMuscleGroupDto request,
        CancellationToken cancellationToken)
    {
        var command = new CreateMuscleGroupCommand { Name = request.Name };
        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<MuscleGroupDto>>(
            muscleGroup =>
            {
                var dto = MuscleGroupDto.FromDomainModel(muscleGroup);
                return CreatedAtAction(nameof(GetMuscleGroup), new { id = dto.Id }, dto);
            },
            error => error.ToObjectResult());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MuscleGroupDto>> UpdateMuscleGroup(
        Guid id,
        [FromBody] UpdateMuscleGroupDto request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateMuscleGroupCommand
        {
            Id = id,
            Name = request.Name
        };

        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<MuscleGroupDto>>(
            muscleGroup => MuscleGroupDto.FromDomainModel(muscleGroup),
            error => error.ToObjectResult());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteMuscleGroup(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteMuscleGroupCommand { Id = id };
        var result = await sender.Send(command, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }
}
