using FluentValidation;

namespace Application.Workouts.Commands;

public class DeleteWorkoutCommandValidator : AbstractValidator<DeleteWorkoutCommand>
{
    public DeleteWorkoutCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
