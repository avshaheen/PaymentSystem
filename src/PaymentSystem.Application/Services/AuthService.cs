using PaymentSystem.Application.Common;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.RequestModels;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.Application.Services;

public class AuthService
{
    private readonly IUserRepository userRepository;
    private readonly IPasswordHashService passwordHashService;
    private readonly IJwtTokenService jwtTokenService;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHashService passwordHashService,
        IJwtTokenService jwtTokenService)
    {
        this.userRepository = userRepository;
        this.passwordHashService = passwordHashService;
        this.jwtTokenService = jwtTokenService;
    }

    public async Task<ServiceReply<TokenVM>> LoginAsync(LoginVM model, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(model.Email.Trim().ToLowerInvariant(), cancellationToken);

        // Same answer for unknown email and wrong password, so nobody can probe which emails exist.
        if (user is null || !passwordHashService.VerifyPassword(user, user.PasswordHash, model.Password))
        {
            return ServiceReply<TokenVM>.Failure(ReplyCode.InvalidCredentials, "Email or password is incorrect.");
        }

        return ServiceReply<TokenVM>.Success(jwtTokenService.GenerateToken(user));
    }
}
