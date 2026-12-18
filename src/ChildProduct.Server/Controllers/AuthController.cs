using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class AuthController(SqlRepository repository, TokenService tokens) : ApiController
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest model, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Login(model));
        UserRecord? user = await repository.GetUserByLogin(model.Login.Trim(),ct);
        if (!PasswordHasher.Verify(model.Password,user?.Hash,user?.Salt,user?.Iterations ?? PasswordHasher.Iterations))
        {
            await repository.Log(user?.Id,"LoginFailed","Auth",user?.Id.ToString(),new { Login=model.Login.Trim() },ct);
            throw new DomainException(401,"Неверный логин или пароль.");
        }
        if (user is null || !user.IsActive)
        {
            await repository.Log(user?.Id,"LoginInactive","Auth",user?.Id.ToString(),new { Login=model.Login.Trim() },ct);
            throw new DomainException(401,"Учётная запись неактивна. Обратитесь к администратору.");
        }
        (string token, DateTime expires) = tokens.Create(user.Id,user.SecurityStamp);
        await repository.Log(user.Id,"LoginSuccess","Auth",user.Id.ToString(),new { user.Login },ct);
        return Ok(new LoginResponse { Token=token,ExpiresAtUtc=expires,User=user.ToDto() });
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult> Register(RegisterRequest model, CancellationToken ct)
    {
        int id = await repository.Register(model,ct);
        return StatusCode(201,new { Id=id,Message="Заявка создана. Администратор должен активировать учётную запись." });
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        UserRecord? user = await repository.GetUserById(Actor,ct);
        return user is null ? throw DomainException.NotFound("Пользователь") : Ok(user.ToDto());
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest model, CancellationToken ct)
    {
        await repository.ChangePassword(Actor,model,ct);
        return NoContent();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await repository.Logout(Actor,ct);
        return NoContent();
    }
}
