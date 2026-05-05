using Bridge.Application.DTOs.Responses;

namespace Bridge.Application.Interfaces;

public interface IJwtService
{
    LoginResponse GenerateToken(Guid userId, string email, string displayName);
}
