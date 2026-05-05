using Bridge.Application.DTOs.Requests;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Application.Services;
using Bridge.Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Bridge.Application.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IPasswordHasher> _passwordHasher;
    private readonly Mock<IJwtService> _jwtService;
    private readonly Mock<IAuditLogRepository> _auditRepo;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _userRepo = new Mock<IUserRepository>();
        _passwordHasher = new Mock<IPasswordHasher>();
        _jwtService = new Mock<IJwtService>();
        _auditRepo = new Mock<IAuditLogRepository>();
        var logger = new Mock<ILogger<AuthService>>();

        _service = new AuthService(
            _userRepo.Object,
            _passwordHasher.Object,
            _jwtService.Object,
            _auditRepo.Object,
            logger.Object);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@test.com",
            DisplayName = "Test",
            PasswordHash = "hashed",
            IsActive = true
        };

        _userRepo.Setup(r => r.GetByEmailAsync("test@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("password", "hashed")).Returns(true);
        _jwtService.Setup(j => j.GenerateToken(user.Id, user.Email, user.DisplayName))
            .Returns(new DTOs.Responses.LoginResponse
            {
                Token = "jwt-token",
                UserId = user.Id,
                DisplayName = user.DisplayName,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            });

        var result = await _service.LoginAsync(
            new LoginRequestDto { Email = "test@test.com", Password = "password" },
            CancellationToken.None);

        result.Token.Should().Be("jwt-token");
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldThrowUnauthorized()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@test.com",
            PasswordHash = "hashed",
            IsActive = true
        };

        _userRepo.Setup(r => r.GetByEmailAsync("test@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("wrong", "hashed")).Returns(false);

        var act = () => _service.LoginAsync(
            new LoginRequestDto { Email = "test@test.com", Password = "wrong" },
            CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Login_WithNonExistentUser_ShouldThrowUnauthorized()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var act = () => _service.LoginAsync(
            new LoginRequestDto { Email = "noone@test.com", Password = "pass" },
            CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Login_WithInactiveUser_ShouldThrowForbidden()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@test.com",
            PasswordHash = "hashed",
            IsActive = false
        };

        _userRepo.Setup(r => r.GetByEmailAsync("test@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var act = () => _service.LoginAsync(
            new LoginRequestDto { Email = "test@test.com", Password = "pass" },
            CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Register_WithNewEmail_ShouldCreateUser()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _passwordHasher.Setup(h => h.Hash("password")).Returns("hashed");
        _userRepo.Setup(r => r.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User u, CancellationToken _) => u);
        _jwtService.Setup(j => j.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new DTOs.Responses.LoginResponse
            {
                Token = "jwt-token",
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            });

        var result = await _service.RegisterAsync(
            new RegisterUserDto { DisplayName = "Test", Email = "new@test.com", Password = "password" },
            CancellationToken.None);

        result.Token.Should().Be("jwt-token");
        _userRepo.Verify(r => r.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ShouldThrowConflict()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("existing@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Email = "existing@test.com" });

        var act = () => _service.RegisterAsync(
            new RegisterUserDto { Email = "existing@test.com", Password = "pass" },
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }
}
