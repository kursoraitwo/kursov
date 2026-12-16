using System.Security.Claims;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public abstract class ApiController : ControllerBase
{
    protected int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int id) ? id : throw new DomainException(401,"Требуется авторизация.");
    protected bool IsAdmin => User.IsInRole(Roles.Admin);
    protected static string? Search(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    protected static void CheckId(int id) { if (id <= 0) throw new DomainException(400,"Некорректный идентификатор."); }
    protected static void CheckOptionalId(int? id) { if (id is <= 0) throw new DomainException(400,"Некорректный идентификатор."); }
    protected static void CheckStatus(string? status, IEnumerable<string> values) { if (status is not null && !values.Contains(status,StringComparer.Ordinal)) throw new DomainException(400,"Недопустимый статус."); }
}
