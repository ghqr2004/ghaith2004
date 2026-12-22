using FluentValidation;

namespace CyberPortal.Application.Admin;

public sealed class UpdateUserRolesRequestValidator : AbstractValidator<UpdateUserRolesRequest>
{
    public UpdateUserRolesRequestValidator()
    {
        RuleFor(x => x.Roles)
            .NotNull()
            .Must(r => r.Count > 0)
            .WithMessage("At least one role must be assigned.");
    }
}
