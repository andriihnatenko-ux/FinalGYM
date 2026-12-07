using Application.Common.Interfaces.Repositories;
using Application.MuscleGroups.Exceptions;
using Domain.MuscleGroups;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.MuscleGroups.Commands;

public record DeleteMuscleGroupCommand : IRequest<Either<MuscleGroupException, Unit>>
{
    public required Guid Id { get; init; }
}

public class DeleteMuscleGroupCommandHandler(IMuscleGroupRepository muscleGroupRepository)
    : IRequestHandler<DeleteMuscleGroupCommand, Either<MuscleGroupException, Unit>>
{
    public async Task<Either<MuscleGroupException, Unit>> Handle(
        DeleteMuscleGroupCommand request,
        CancellationToken cancellationToken)
    {
        var muscleGroupId = new MuscleGroupId(request.Id);
        var muscleGroupOption = await muscleGroupRepository.GetById(muscleGroupId, cancellationToken);

        return await muscleGroupOption.Match<Task<Either<MuscleGroupException, Unit>>>(
            Some: muscleGroup => DeleteEntity(muscleGroup, cancellationToken),
            None: () => Task.FromResult<Either<MuscleGroupException, Unit>>(
                new MuscleGroupNotFoundException(muscleGroupId)));
    }

    private async Task<Either<MuscleGroupException, Unit>> DeleteEntity(
        MuscleGroup muscleGroup,
        CancellationToken cancellationToken)
    {
        if (await muscleGroupRepository.IsInUse(muscleGroup.Id, cancellationToken))
        {
            return new MuscleGroupInUseException(muscleGroup.Id);
        }

        try
        {
            await muscleGroupRepository.Delete(muscleGroup, cancellationToken);
            return Unit.Default;
        }
        catch (Exception exception)
        {
            return new MuscleGroupUnhandledException(muscleGroup.Id, exception);
        }
    }
}
