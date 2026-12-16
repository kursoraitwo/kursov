using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class TasksController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> List([FromQuery] int? productId, [FromQuery] string? status, [FromQuery] string? search, CancellationToken ct) { CheckOptionalId(productId); CheckStatus(status,Statuses.Task); return Ok(await repository.Tasks(productId,status,Search(search),ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Task(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Задача"); }

    [HttpPost]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<TaskDto>> Create(TaskSave model, CancellationToken ct) { int id=await repository.CreateTask(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Task(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<TaskDto>> Update(int id, TaskSave model, CancellationToken ct) { CheckId(id); await repository.UpdateTask(id,model,Actor,ct); return Ok(await repository.Task(id,ct)); }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles=Roles.ManagerOrHead)]
    public async Task<IActionResult> Status(int id, TaskStatusRequest model, CancellationToken ct) { CheckId(id); await repository.UpdateTaskStatus(id,model,Actor,ct); return NoContent(); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteTask(id,Actor,ct); return NoContent(); }
}
