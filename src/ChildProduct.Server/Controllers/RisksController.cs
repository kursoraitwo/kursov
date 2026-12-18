using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class RisksController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RiskDto>>> List([FromQuery] int? productId, [FromQuery] string? status, [FromQuery] string? search, CancellationToken ct) { CheckOptionalId(productId); CheckStatus(status,Statuses.Risk); return Ok(await repository.Risks(productId,status,Search(search),ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RiskDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Risk(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Риск"); }

    [HttpPost]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<RiskDto>> Create(RiskSave model, CancellationToken ct) { int id=await repository.CreateRisk(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Risk(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<RiskDto>> Update(int id, RiskSave model, CancellationToken ct) { CheckId(id); await repository.UpdateRisk(id,model,Actor,ct); return Ok(await repository.Risk(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteRisk(id,Actor,ct); return NoContent(); }
}
