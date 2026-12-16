using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class ClientsController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClientDto>>> List([FromQuery] string? search,[FromQuery] string? type,[FromQuery] string? status,CancellationToken ct) => Ok(await repository.Clients(Search(search),type,status,ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientDto>> Get(int id,CancellationToken ct) { CheckId(id); return await repository.Client(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Клиент"); }

    [HttpPost, Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientDto>> Create(ClientSave model,CancellationToken ct) { int id=await repository.CreateClient(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Client(id,ct)); }

    [HttpPut("{id:int}"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientDto>> Update(int id,ClientSave model,CancellationToken ct) { CheckId(id); await repository.UpdateClient(id,model,Actor,ct); return Ok(await repository.Client(id,ct)); }

    [HttpPatch("{id:int}/status"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientDto>> Status(int id,ClientStatusRequest model,CancellationToken ct) { CheckId(id); await repository.UpdateClientStatus(id,model,Actor,ct); return Ok(await repository.Client(id,ct)); }

    [HttpGet("{id:int}/relationships")]
    public async Task<ActionResult<IReadOnlyList<ClientRelationshipDto>>> Relationships(int id,CancellationToken ct) { CheckId(id); if (await repository.Client(id,ct) is null) throw DomainException.NotFound("Клиент"); return Ok(await repository.ClientRelationships(id,ct)); }

    [HttpGet("{id:int}/products"), Authorize(Roles=Roles.ClientServices)]
    public async Task<ActionResult<IReadOnlyList<ClientProductDto>>> Products(int id,CancellationToken ct) { CheckId(id); if (await repository.Client(id,ct) is null) throw DomainException.NotFound("Клиент"); return Ok(await repository.ClientProducts(id,null,null,null,null,ct)); }
}
