using FluentValidation;

namespace Application.Workouts.Commands;

public class CreateWorkoutCommandValidator : AbstractValidator<CreateWorkoutCommand>
{
    public CreateWorkoutCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(255);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(500);

        RuleFor(x => x.ScheduledAt)
            .Must(x => x != default)
            .WithMessage("Scheduled at is required");

        RuleFor(x => x.Exercises)
            .NotEmpty();

        RuleForEach(x => x.Exercises).ChildRules(exercise =>
        {
            exercise.RuleFor(x => x.ExerciseId)
                .NotEmpty();

            exercise.RuleFor(x => x.Sets)
                .InclusiveBetween(1, 100);

            exercise.RuleFor(x => x.Reps)
                .InclusiveBetween(1, 100);
        });
    }
}
