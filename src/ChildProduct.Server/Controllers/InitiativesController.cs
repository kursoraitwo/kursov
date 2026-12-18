using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class InitiativesController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InitiativeDto>>> List([FromQuery] int? productId, [FromQuery] string? status, [FromQuery] string? search, CancellationToken ct) { CheckOptionalId(productId); CheckStatus(status,Statuses.Initiative); return Ok(await repository.Initiatives(productId,status,Search(search),ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InitiativeDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Initiative(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Инициатива"); }

    [HttpPost]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<InitiativeDto>> Create(InitiativeSave model, CancellationToken ct) { int id=await repository.CreateInitiative(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Initiative(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<InitiativeDto>> Update(int id, InitiativeSave model, CancellationToken ct) { CheckId(id); await repository.UpdateInitiative(id,model,Actor,ct); return Ok(await repository.Initiative(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.ProductManager+","+Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteInitiative(id,Actor,IsAdmin,ct); return NoContent(); }

    [HttpPost("{id:int}/submit")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Submit(int id, CancellationToken ct) { CheckId(id); await repository.SubmitInitiative(id,Actor,ct); return NoContent(); }

    [HttpPost("{id:int}/withdraw")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Withdraw(int id, CancellationToken ct) { CheckId(id); await repository.WithdrawInitiative(id,Actor,ct); return NoContent(); }

    [HttpPost("{id:int}/decision")]
    [Authorize(Roles=Roles.Head)]
    public async Task<IActionResult> Decision(int id, DecisionRequest model, CancellationToken ct) { CheckId(id); await repository.DecideInitiative(id,model,Actor,ct); return NoContent(); }
}
