using FluentValidation;
using LmsApi.Application.DTOs.Users;

namespace LmsApi.Application.Validators;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .MaximumLength(100).When(x => x.FirstName is not null);
        RuleFor(x => x.LastName)
            .MaximumLength(100).When(x => x.LastName is not null);
    }
}
