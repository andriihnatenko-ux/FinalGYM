using FluentValidation;

namespace Application.MuscleGroups.Commands;

public class DeleteMuscleGroupCommandValidator : AbstractValidator<DeleteMuscleGroupCommand>
{
    public DeleteMuscleGroupCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
