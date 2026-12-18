using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class UsersController(SqlRepository repository) : ApiController
{
    [HttpGet]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> List([FromQuery] string? search, [FromQuery] bool? active, CancellationToken ct) => Ok(await repository.Users(Search(search),active,ct));

    [HttpGet("assignees")]
    [Authorize(Roles=Roles.ManagerOrHead)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> Assignees(CancellationToken ct) => Ok(await repository.Assignees(ct));

    [HttpGet("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<UserDto>> Get(int id, CancellationToken ct) { CheckId(id); UserRecord? user=await repository.GetUserById(id,ct); return user is null ? throw DomainException.NotFound("Пользователь") : Ok(user.ToDto()); }

    [HttpPost]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<UserDto>> Create(UserSave model, CancellationToken ct) { int id=await repository.CreateUser(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },(await repository.GetUserById(id,ct))!.ToDto()); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<UserDto>> Update(int id, UserSave model, CancellationToken ct) { CheckId(id); await repository.UpdateUser(id,model,Actor,ct); return Ok((await repository.GetUserById(id,ct))!.ToDto()); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeactivateUser(id,Actor,ct); return NoContent(); }
}
