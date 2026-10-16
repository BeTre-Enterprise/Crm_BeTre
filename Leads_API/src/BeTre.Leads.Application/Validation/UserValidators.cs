using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.Users.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class UserCreateRequestValidator : AbstractValidator<UserCreateRequest>
{
    public UserCreateRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.roles)
            .NotEmpty()
            .Must(BeValidRoles)
            .WithMessage("Roles deve conter apenas valores validos e sem duplicidade.");
    }

    private static bool BeValidRoles(string[]? roles)
    {
        return roles is { Length: > 0 } &&
            roles.All(role => AuthRoles.All.Any(valid => string.Equals(valid, role?.Trim(), StringComparison.OrdinalIgnoreCase))) &&
            roles.Select(x => x.Trim().ToLowerInvariant()).Distinct().Count() == roles.Length;
    }
}

public sealed class UserUpdateRequestValidator : AbstractValidator<UserUpdateRequest>
{
    public UserUpdateRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.roles)
            .NotEmpty()
            .Must(BeValidRoles)
            .WithMessage("Roles deve conter apenas valores validos e sem duplicidade.");
    }

    private static bool BeValidRoles(string[]? roles)
    {
        return roles is { Length: > 0 } &&
            roles.All(role => AuthRoles.All.Any(valid => string.Equals(valid, role?.Trim(), StringComparison.OrdinalIgnoreCase))) &&
            roles.Select(x => x.Trim().ToLowerInvariant()).Distinct().Count() == roles.Length;
    }
}
