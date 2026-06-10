using Deckly.API.Controllers;
using Deckly.API.DTOs;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using System.Security.Claims;

namespace Deckly.Tests;

public class AuthControllerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();

    private static readonly IConfiguration Config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            { "Jwt:Key", "test_super_secret_key_that_is_at_least_32_chars!" },
            { "Jwt:Issuer", "TestIssuer" },
            { "Jwt:Audience", "TestAudience" },
            { "Jwt:ExpiryHours", "1" }
        })
        .Build();

    private AuthController CreateController(int? userId = null)
    {
        var controller = new AuthController(_userRepo.Object, Config);
        if (userId.HasValue)
        {
            var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims))
                }
            };
        }
        return controller;
    }

    [Fact]
    public async Task Register_ReturnsConflict_WhenUsernameAlreadyExists()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("taken"))
            .ReturnsAsync(new User { Username = "taken" });

        var result = await CreateController().Register(new RegisterDto { Username = "taken", Password = "pass" });

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Register_ReturnsOkWithTokenAndUsername_WhenRegistrationSucceeds()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("newuser")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.CreateAsync(It.IsAny<User>()))
            .ReturnsAsync((User u) => { u.Id = 1; return u; });

        var result = await CreateController().Register(new RegisterDto { Username = "newuser", Password = "pass123" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.Equal("newuser", dto.Username);
        Assert.NotEmpty(dto.Token);
    }

    [Fact]
    public async Task Register_HashesPasswordBeforeStoring()
    {
        User? captured = null;
        _userRepo.Setup(r => r.GetByUsernameAsync(It.IsAny<string>())).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.CreateAsync(It.IsAny<User>()))
            .Callback<User>(u => captured = u)
            .ReturnsAsync((User u) => { u.Id = 1; return u; });

        await CreateController().Register(new RegisterDto { Username = "user", Password = "plaintext" });

        Assert.NotNull(captured);
        Assert.NotEqual("plaintext", captured!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("plaintext", captured.PasswordHash));
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenUserDoesNotExist()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("nobody")).ReturnsAsync((User?)null);

        var result = await CreateController().Login(new LoginDto { Username = "nobody", Password = "pass" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenPasswordIsIncorrect()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("correct");
        _userRepo.Setup(r => r.GetByUsernameAsync("user"))
            .ReturnsAsync(new User { Id = 1, Username = "user", PasswordHash = hash });

        var result = await CreateController().Login(new LoginDto { Username = "user", Password = "wrong" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task Login_ReturnsOkWithTokenAndUsername_WhenCredentialsAreCorrect()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("secret");
        _userRepo.Setup(r => r.GetByUsernameAsync("user"))
            .ReturnsAsync(new User { Id = 1, Username = "user", PasswordHash = hash });

        var result = await CreateController().Login(new LoginDto { Username = "user", Password = "secret" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.Equal("user", dto.Username);
        Assert.NotEmpty(dto.Token);
    }

    [Fact]
    public async Task ChangeUsername_ReturnsConflict_WhenNewUsernameIsAlreadyTaken()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("taken"))
            .ReturnsAsync(new User { Username = "taken" });

        var result = await CreateController(userId: 1).ChangeUsername(new ChangeUsernameDto { NewUsername = "taken" });

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task ChangeUsername_ReturnsNotFound_WhenUserDoesNotExist()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("newname")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.UpdateUsernameAsync(1, "newname")).ReturnsAsync((User?)null);

        var result = await CreateController(userId: 1).ChangeUsername(new ChangeUsernameDto { NewUsername = "newname" });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ChangeUsername_ReturnsOkWithUpdatedUsername_OnSuccess()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("newname")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.UpdateUsernameAsync(1, "newname"))
            .ReturnsAsync(new User { Id = 1, Username = "newname" });

        var result = await CreateController(userId: 1).ChangeUsername(new ChangeUsernameDto { NewUsername = "newname" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var username = ok.Value!.GetType().GetProperty("Username")!.GetValue(ok.Value) as string;
        Assert.Equal("newname", username);
    }

    [Fact]
    public async Task ChangePassword_ReturnsUnauthorized_WhenOldPasswordIsIncorrect()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("correctpass");
        _userRepo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new User { Id = 1, Username = "user", PasswordHash = hash });

        var result = await CreateController(userId: 1).ChangePassword(new ChangePasswordDto { OldPassword = "wrongpass", NewPassword = "newpass" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task ChangePassword_ReturnsNotFound_WhenUserDoesNotExist()
    {
        _userRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync((User?)null);

        var result = await CreateController(userId: 1).ChangePassword(new ChangePasswordDto { OldPassword = "old", NewPassword = "new" });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ChangePassword_ReturnsOk_OnSuccess()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("oldpass");
        _userRepo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new User { Id = 1, Username = "user", PasswordHash = hash });
        _userRepo.Setup(r => r.UpdatePasswordAsync(1, It.IsAny<string>()))
            .ReturnsAsync(new User { Id = 1, Username = "user" });

        var result = await CreateController(userId: 1).ChangePassword(new ChangePasswordDto { OldPassword = "oldpass", NewPassword = "newpass" });

        Assert.IsType<OkObjectResult>(result);
    }
}
