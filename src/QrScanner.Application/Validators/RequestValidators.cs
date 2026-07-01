using FluentValidation;
using QrScanner.Application.DTOs;
using QrScanner.Domain.Enums;

namespace QrScanner.Application.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
    }
}

public class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class VerifyQrRequestValidator : AbstractValidator<VerifyQrRequest>
{
    public VerifyQrRequestValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Hash).NotEmpty().MaximumLength(128);
        RuleFor(x => x.DeviceInfo).MaximumLength(500).When(x => x.DeviceInfo != null);
    }
}

public class GenerateQrRequestValidator : AbstractValidator<GenerateQrRequest>
{
    public GenerateQrRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ExpiresInDays).InclusiveBetween(1, 3650).When(x => x.ExpiresInDays.HasValue);
    }
}

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Password).MinimumLength(6).When(x => !string.IsNullOrWhiteSpace(x.Password));
        RuleFor(x => x.Role).IsInEnum().When(x => x.Role.HasValue);
    }
}
