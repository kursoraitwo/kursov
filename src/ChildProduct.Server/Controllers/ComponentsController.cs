using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class ComponentsController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ComponentDto>>> List([FromQuery] int? productId, [FromQuery] string? search, [FromQuery] string? status, CancellationToken ct) { CheckOptionalId(productId); CheckStatus(status,Statuses.Component); return Ok(await repository.Components(productId,Search(search),status,ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComponentDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Component(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Компонент"); }

    [HttpGet("{id:int}/clients"), Authorize(Roles=Roles.ClientServices)]
    public async Task<ActionResult<IReadOnlyList<ClientDto>>> Clients(int id,CancellationToken ct) { CheckId(id); if (await repository.Component(id,ct) is null) throw DomainException.NotFound("Компонент"); return Ok(await repository.ComponentClients(id,ct)); }

    [HttpGet("{id:int}/service-settings"), Authorize(Roles=Roles.ClientServices)]
    public async Task<ActionResult<ComponentServiceSettingsDto>> ServiceSettings(int id,CancellationToken ct) { CheckId(id); return await repository.ComponentService(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Компонент"); }

    [HttpGet("service-settings"), Authorize(Roles=Roles.ClientServices)]
    public async Task<ActionResult<IReadOnlyList<ComponentServiceSettingsDto>>> ServiceSettingsList([FromQuery] int? productId,CancellationToken ct) { CheckOptionalId(productId); return Ok(await repository.ComponentServices(productId,ct)); }

    [HttpPut("{id:int}/service-settings"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ComponentServiceSettingsDto>> SaveServiceSettings(int id,ComponentServiceSettingsSave model,CancellationToken ct) { CheckId(id); await repository.SaveComponentService(id,model,Actor,ct); return Ok(await repository.ComponentService(id,ct)); }

    [HttpPost]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ComponentDto>> Create(ComponentSave model, CancellationToken ct) { int id=await repository.CreateComponent(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Component(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ComponentDto>> Update(int id, ComponentSave model, CancellationToken ct) { CheckId(id); await repository.UpdateComponent(id,model,Actor,ct); return Ok(await repository.Component(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteComponent(id,Actor,ct); return NoContent(); }
}
