using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Entities;

namespace PaymentSystem.Application.Interfaces;

public interface IJwtTokenService
{
    TokenVM GenerateToken(User user);
}
