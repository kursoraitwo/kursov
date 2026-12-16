using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class DocumentsController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DocumentDto>>> List([FromQuery] int? productId, [FromQuery] string? search, CancellationToken ct) { CheckOptionalId(productId); return Ok(await repository.Documents(productId,Search(search),ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DocumentDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Document(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Документ"); }

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, CancellationToken ct) { CheckId(id); DocumentContent? item=await repository.DocumentContent(id,ct); return item is null ? throw DomainException.NotFound("Документ") : File(item.Content,item.ContentType,item.FileName); }

    [HttpPost]
    [Authorize(Roles=Roles.ProductManager)]
    [RequestSizeLimit(15_000_000)]
    public async Task<ActionResult<DocumentDto>> Upload(DocumentUpload model, CancellationToken ct) { int id=await repository.UploadDocument(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Document(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteDocument(id,Actor,ct); return NoContent(); }
}
