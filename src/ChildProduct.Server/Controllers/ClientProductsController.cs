using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

[Authorize(Roles=Roles.ClientServices)]
public sealed class ClientProductsController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClientProductDto>>> List([FromQuery] int? clientId,[FromQuery] int? componentId,[FromQuery] string? status,[FromQuery] string? category,[FromQuery] string? search,CancellationToken ct) { CheckOptionalId(clientId); CheckOptionalId(componentId); return Ok(await repository.ClientProducts(clientId,componentId,status,category,Search(search),ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientProductDto>> Get(int id,CancellationToken ct) { CheckId(id); return await repository.ClientProduct(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Подключение"); }

    [HttpGet("{id:int}/history")]
    public async Task<ActionResult<IReadOnlyList<ClientProductHistoryDto>>> History(int id,CancellationToken ct) { CheckId(id); if (await repository.ClientProduct(id,ct) is null) throw DomainException.NotFound("Подключение"); return Ok(await repository.ClientProductHistory(id,ct)); }

    [HttpPost, Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientProductDto>> Create(ClientProductSave model,CancellationToken ct) { int id=await repository.CreateClientProduct(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.ClientProduct(id,ct)); }

    [HttpPut("{id:int}"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientProductDto>> Update(int id,ClientProductSave model,CancellationToken ct) { CheckId(id); await repository.UpdateClientProduct(id,model,Actor,ct); return Ok(await repository.ClientProduct(id,ct)); }

    [HttpPatch("{id:int}/status"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientProductDto>> Status(int id,ClientProductStatusRequest model,CancellationToken ct) { CheckId(id); await repository.UpdateClientProductStatus(id,model,Actor,ct); return Ok(await repository.ClientProduct(id,ct)); }
}
