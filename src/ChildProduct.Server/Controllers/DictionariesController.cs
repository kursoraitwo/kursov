using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class DictionariesController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DictionaryItemDto>>> List([FromQuery] string? category, CancellationToken ct) { if (category is not null && !DictionaryCodes.Categories.Contains(category)) throw new DomainException(400,"Недопустимая категория."); return Ok(await repository.Dictionaries(category,ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DictionaryItemDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Dictionary(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Элемент справочника"); }

    [HttpPost]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<DictionaryItemDto>> Create(DictionarySave model, CancellationToken ct) { int id=await repository.CreateDictionary(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Dictionary(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<ActionResult<DictionaryItemDto>> Update(int id, DictionarySave model, CancellationToken ct) { CheckId(id); await repository.UpdateDictionary(id,model,Actor,ct); return Ok(await repository.Dictionary(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteDictionary(id,Actor,ct); return NoContent(); }
}
