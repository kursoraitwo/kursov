using ChildProduct.Server.Data;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class ClientRelationshipsController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClientRelationshipDto>>> List([FromQuery] int clientId,CancellationToken ct) { CheckId(clientId); return Ok(await repository.ClientRelationships(clientId,ct)); }

    [HttpPost, Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ClientRelationshipDto>> Create(ClientRelationshipSave model,CancellationToken ct) { int id=await repository.CreateClientRelationship(model,Actor,ct); var relationship=(await repository.ClientRelationships(model.ChildClientId,ct)).First(r=>r.RelationshipId==id); return Created($"api/ClientRelationships?clientId={model.ChildClientId}",relationship); }

    [HttpDelete("{id:int}"), Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Delete(int id,CancellationToken ct) { CheckId(id); await repository.DeleteClientRelationship(id,Actor,ct); return NoContent(); }
}
