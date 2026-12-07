using Domain.Clients;
using FluentValidation;

namespace Application.Clients.Commands;

public class UpdateClientCommandValidator : AbstractValidator<UpdateClientCommand>
{
    public UpdateClientCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Age)
            .InclusiveBetween(1, 120);

        RuleFor(x => x.HeightCm)
            .InclusiveBetween(50m, 300m);

        RuleFor(x => x.WeightKg)
            .InclusiveBetween(20m, 500m);

        RuleFor(x => x.BodyFatPercentage)
            .InclusiveBetween(0m, 100m);

        RuleFor(x => x.Gender)
            .NotEmpty()
            .Must(Genders.IsValid)
            .WithMessage("Gender must be one of: Male, Female, Other");

        RuleFor(x => x.WorkoutId)
            .NotEmpty()
            .When(x => x.WorkoutId.HasValue);
    }
}
