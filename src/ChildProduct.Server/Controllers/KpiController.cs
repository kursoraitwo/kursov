using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class KpiController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<KpiDto>>> List([FromQuery] int? productId, [FromQuery] string? search, CancellationToken ct) { CheckOptionalId(productId); return Ok(await repository.Kpis(productId,Search(search),ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<KpiDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Kpi(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Показатель KPI"); }

    [HttpPost]
    [Authorize(Roles=Roles.Analyst)]
    public async Task<ActionResult<KpiDto>> Create(KpiSave model, CancellationToken ct) { int id=await repository.CreateKpi(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Kpi(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.Analyst)]
    public async Task<ActionResult<KpiDto>> Update(int id, KpiSave model, CancellationToken ct) { CheckId(id); await repository.UpdateKpi(id,model,Actor,ct); return Ok(await repository.Kpi(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.Analyst)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteKpi(id,Actor,ct); return NoContent(); }

    [HttpGet("{id:int}/values")]
    public async Task<ActionResult<IReadOnlyList<KpiValueDto>>> Values(int id, CancellationToken ct) { CheckId(id); return Ok(await repository.KpiValues(id,ct)); }

    [HttpGet("{id:int}/values/{valueId:int}")]
    public async Task<ActionResult<KpiValueDto>> Value(int id, int valueId, CancellationToken ct) { CheckId(id); CheckId(valueId); return await repository.KpiValue(id,valueId,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Значение KPI"); }

    [HttpPost("{id:int}/values")]
    [Authorize(Roles=Roles.Analyst)]
    public async Task<ActionResult<KpiValueDto>> CreateValue(int id, KpiValueSave model, CancellationToken ct) { CheckId(id); int valueId=await repository.CreateKpiValue(id,model,Actor,ct); return CreatedAtAction(nameof(Value),new { id,valueId },await repository.KpiValue(id,valueId,ct)); }

    [HttpPut("{id:int}/values/{valueId:int}")]
    [Authorize(Roles=Roles.Analyst)]
    public async Task<ActionResult<KpiValueDto>> UpdateValue(int id, int valueId, KpiValueSave model, CancellationToken ct) { CheckId(id); CheckId(valueId); await repository.UpdateKpiValue(id,valueId,model,Actor,ct); return Ok(await repository.KpiValue(id,valueId,ct)); }

    [HttpDelete("{id:int}/values/{valueId:int}")]
    [Authorize(Roles=Roles.Analyst)]
    public async Task<IActionResult> DeleteValue(int id, int valueId, CancellationToken ct) { CheckId(id); CheckId(valueId); await repository.DeleteKpiValue(id,valueId,Actor,ct); return NoContent(); }
}
