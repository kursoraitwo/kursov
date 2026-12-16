using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

[Authorize(Roles=Roles.ClientServices)]
public sealed class GiftsController(SqlRepository repository) : ApiController
{
    [HttpGet("catalog")]
    public async Task<ActionResult<IReadOnlyList<GiftCatalogDto>>> Catalog([FromQuery] bool? active,CancellationToken ct) => Ok(await repository.GiftCatalog(active,ct));

    [HttpGet("catalog/{id:int}")]
    public async Task<ActionResult<GiftCatalogDto>> CatalogItem(int id,CancellationToken ct) { CheckId(id); return await repository.GiftCatalogItem(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Подарок"); }

    [HttpPost("catalog"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<GiftCatalogDto>> CreateCatalog(GiftCatalogSave model,CancellationToken ct) { int id=await repository.CreateGiftCatalog(model,Actor,ct); return CreatedAtAction(nameof(CatalogItem),new { id },await repository.GiftCatalogItem(id,ct)); }

    [HttpPut("catalog/{id:int}"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<GiftCatalogDto>> UpdateCatalog(int id,GiftCatalogSave model,CancellationToken ct) { CheckId(id); await repository.UpdateGiftCatalog(id,model,Actor,ct); return Ok(await repository.GiftCatalogItem(id,ct)); }

    [HttpGet("issuances")]
    public async Task<ActionResult<IReadOnlyList<GiftIssuanceDto>>> Issuances([FromQuery] int? clientId,[FromQuery] string? status,CancellationToken ct) { CheckOptionalId(clientId); return Ok(await repository.GiftIssuances(clientId,status,ct)); }

    [HttpGet("issuances/{id:int}")]
    public async Task<ActionResult<GiftIssuanceDto>> Issuance(int id,CancellationToken ct) { CheckId(id); return await repository.GiftIssuance(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Выдача подарка"); }

    [HttpPost("issuances"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<GiftIssuanceDto>> Assign(GiftIssuanceSave model,CancellationToken ct) { int id=await repository.AssignGift(model,Actor,ct); return CreatedAtAction(nameof(Issuance),new { id },await repository.GiftIssuance(id,ct)); }

    [HttpPatch("issuances/{id:int}/status"), Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<GiftIssuanceDto>> Status(int id,GiftStatusRequest model,CancellationToken ct) { CheckId(id); await repository.UpdateGiftStatus(id,model,Actor,ct); return Ok(await repository.GiftIssuance(id,ct)); }
}
