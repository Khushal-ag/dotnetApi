using FluentValidation;
using LmsApi.Application.DTOs.Courses;

namespace LmsApi.Application.Validators;

public class CreateCourseRequestValidator : AbstractValidator<CreateCourseRequest>
{
    public CreateCourseRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200);
        RuleFor(x => x.Description)
            .MaximumLength(2000).When(x => x.Description is not null);
        RuleFor(x => x.Credits)
            .InclusiveBetween(1, 24).WithMessage("Credits must be between 1 and 24.");
    }
}
