using Application.Common.Interfaces.Repositories;
using Application.MuscleGroups.Exceptions;
using Domain.MuscleGroups;
using LanguageExt;
using MediatR;

namespace Application.MuscleGroups.Commands;

public record UpdateMuscleGroupCommand : IRequest<Either<MuscleGroupException, MuscleGroup>>
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}

public class UpdateMuscleGroupCommandHandler(IMuscleGroupRepository muscleGroupRepository)
    : IRequestHandler<UpdateMuscleGroupCommand, Either<MuscleGroupException, MuscleGroup>>
{
    public async Task<Either<MuscleGroupException, MuscleGroup>> Handle(
        UpdateMuscleGroupCommand request,
        CancellationToken cancellationToken)
    {
        var muscleGroupId = new MuscleGroupId(request.Id);
        var muscleGroupOption = await muscleGroupRepository.GetById(muscleGroupId, cancellationToken);

        return await muscleGroupOption.Match<Task<Either<MuscleGroupException, MuscleGroup>>>(
            Some: muscleGroup => UpdateEntity(muscleGroup, request, cancellationToken),
            None: () => Task.FromResult<Either<MuscleGroupException, MuscleGroup>>(
                new MuscleGroupNotFoundException(muscleGroupId)));
    }

    private async Task<Either<MuscleGroupException, MuscleGroup>> UpdateEntity(
        MuscleGroup muscleGroup,
        UpdateMuscleGroupCommand request,
        CancellationToken cancellationToken)
    {
        var muscleGroupWithSameName = await muscleGroupRepository.GetByName(
            request.Name,
            cancellationToken);

        if (muscleGroupWithSameName.Match(x => x.Id != muscleGroup.Id, () => false))
        {
            return new MuscleGroupAlreadyExistsException(muscleGroup.Id, request.Name);
        }

        try
        {
            muscleGroup.UpdateDetails(request.Name);
            return await muscleGroupRepository.Update(muscleGroup, cancellationToken);
        }
        catch (Exception exception)
        {
            return new MuscleGroupUnhandledException(muscleGroup.Id, exception);
        }
    }
}
