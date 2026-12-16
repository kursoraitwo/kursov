using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

[Authorize(Roles=Roles.Admin)]
public sealed class AuditController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditDto>>> List([FromQuery] string? search, [FromQuery] string? action, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (from is { } f && to is { } t && f>t) throw new DomainException(400,"Начало периода не может быть позже конца.");
        return Ok(await repository.AuditLogs(Search(search),Search(action),from,to,ct));
    }
}
