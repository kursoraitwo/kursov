using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class RolesController(SqlRepository repository) : ApiController
{
    [HttpGet]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> List(CancellationToken ct) => Ok(await repository.Roles(ct));

    [HttpGet("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<RoleDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Role(id,ct) is { } role ? Ok(role) : throw DomainException.NotFound("Роль"); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<RoleDto>> Update(int id, RoleSave model, CancellationToken ct) { CheckId(id); await repository.UpdateRole(id,model,Actor,ct); return Ok(await repository.Role(id,ct)); }
}
