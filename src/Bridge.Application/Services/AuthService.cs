using Bridge.Application.DTOs.Requests;
using Bridge.Application.DTOs.Responses;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Bridge.Application.Services;

public class AuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepo,
        IPasswordHasher passwordHasher,
        IJwtService jwtService,
        IAuditLogRepository auditRepo,
        ILogger<AuthService> logger)
    {
        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
        _auditRepo = auditRepo;
        _logger = logger;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequestDto dto, CancellationToken ct)
    {
        var user = await _userRepo.GetByEmailAsync(dto.Email, ct)
            ?? throw new UnauthorizedException("Invalid email or password.");

        if (!user.IsActive)
            throw new ForbiddenException("Account is deactivated.");

        if (!_passwordHasher.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        var response = _jwtService.GenerateToken(user.Id, user.Email, user.DisplayName);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.UserLogin,
            EntityType = nameof(User),
            EntityId = user.Id,
            UserId = user.Id,
            Message = $"User '{user.Email}' logged in",
            CreatedAt = DateTime.UtcNow
        }, ct);

        _logger.LogInformation("User {Email} logged in", user.Email);
        return response;
    }

    public async Task<LoginResponse> RegisterAsync(RegisterUserDto dto, CancellationToken ct)
    {
        var existing = await _userRepo.GetByEmailAsync(dto.Email, ct);
        if (existing != null)
            throw new ConflictException("A user with this email already exists.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            DisplayName = dto.DisplayName,
            Email = dto.Email.ToLowerInvariant(),
            PasswordHash = _passwordHasher.Hash(dto.Password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepo.CreateAsync(user, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.UserCreated,
            EntityType = nameof(User),
            EntityId = user.Id,
            UserId = user.Id,
            Message = $"User '{user.Email}' registered",
            CreatedAt = DateTime.UtcNow
        }, ct);

        _logger.LogInformation("User {Email} registered", user.Email);
        return _jwtService.GenerateToken(user.Id, user.Email, user.DisplayName);
    }
}
