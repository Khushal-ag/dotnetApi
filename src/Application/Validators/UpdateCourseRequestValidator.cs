using FluentValidation;
using LmsApi.Application.DTOs.Courses;

namespace LmsApi.Application.Validators;

public class UpdateCourseRequestValidator : AbstractValidator<UpdateCourseRequest>
{
    public UpdateCourseRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200).When(x => x.Title is not null);
        RuleFor(x => x.Description)
            .MaximumLength(2000).When(x => x.Description is not null);
        RuleFor(x => x.Credits)
            .InclusiveBetween(1, 24).When(x => x.Credits.HasValue);
    }
}
