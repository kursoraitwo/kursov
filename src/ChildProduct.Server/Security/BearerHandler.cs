using System.Security.Claims;
using System.Text.Encodings.Web;
using ChildProduct.Server.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ChildProduct.Server.Security;

public sealed class BearerHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, TokenService tokens, SqlRepository repository) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(header)) return AuthenticateResult.NoResult();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return AuthenticateResult.Fail("Неверная схема авторизации.");
        TokenIdentity? token = tokens.Validate(header[7..].Trim());
        if (token is null) return AuthenticateResult.Fail("Токен недействителен или истёк.");
        UserRecord? user = await repository.GetUserById(token.UserId, Context.RequestAborted);
        if (user is null || !user.IsActive || user.SecurityStamp != token.Stamp) return AuthenticateResult.Fail("Учётная запись недоступна.");
        Claim[] claims = [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.Login), new(ClaimTypes.Role, user.RoleCode), new("fullName", user.FullName)];
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}
