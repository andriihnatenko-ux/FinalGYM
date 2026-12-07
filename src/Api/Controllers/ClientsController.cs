using Api.Dtos;
using Api.Modules.Errors;
using Application.Clients.Commands;
using Application.Common.Interfaces.Queries;
using Domain.Clients;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("clients")]
[ApiController]
public class ClientsController(ISender sender, IClientQueries clientQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClientDto>>> GetClients(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var clients = await clientQueries.GetAll(search, cancellationToken);
        return Ok(clients.Select(ClientDto.FromDomainModel).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClientDto>> GetClient(Guid id, CancellationToken cancellationToken)
    {
        var clientOption = await clientQueries.GetById(new ClientId(id), cancellationToken);
        return clientOption.Match<ActionResult<ClientDto>>(
            client => ClientDto.FromDomainModel(client),
            () => NotFound());
    }

    [HttpPost]
    public async Task<ActionResult<ClientDto>> CreateClient(
        [FromBody] CreateClientDto request,
        CancellationToken cancellationToken)
    {
        var command = new CreateClientCommand
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Age = request.Age,
            HeightCm = request.HeightCm,
            WeightKg = request.WeightKg,
            BodyFatPercentage = request.BodyFatPercentage,
            Gender = request.Gender,
            WorkoutId = request.WorkoutId
        };

        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<ClientDto>>(
            client =>
            {
                var dto = ClientDto.FromDomainModel(client);
                return CreatedAtAction(nameof(GetClient), new { id = dto.Id }, dto);
            },
            error => error.ToObjectResult());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ClientDto>> UpdateClient(
        Guid id,
        [FromBody] UpdateClientDto request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateClientCommand
        {
            Id = id,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Age = request.Age,
            HeightCm = request.HeightCm,
            WeightKg = request.WeightKg,
            BodyFatPercentage = request.BodyFatPercentage,
            Gender = request.Gender,
            WorkoutId = request.WorkoutId
        };

        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<ClientDto>>(
            client => ClientDto.FromDomainModel(client),
            error => error.ToObjectResult());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteClient(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteClientCommand { Id = id };
        var result = await sender.Send(command, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }
}
