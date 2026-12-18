using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class ProductsController(SqlRepository repository) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> List([FromQuery] string? search, [FromQuery] string? status, CancellationToken ct) { CheckStatus(status,Statuses.Product); return Ok(await repository.Products(Search(search),status,ct)); }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> Get(int id, CancellationToken ct) { CheckId(id); return await repository.Product(id,ct) is { } item ? Ok(item) : throw DomainException.NotFound("Продукт"); }

    [HttpPost]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ProductDto>> Create(ProductSave model, CancellationToken ct) { int id=await repository.CreateProduct(model,Actor,ct); return CreatedAtAction(nameof(Get),new { id },await repository.Product(id,ct)); }

    [HttpPut("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<ActionResult<ProductDto>> Update(int id, ProductSave model, CancellationToken ct) { CheckId(id); await repository.UpdateProduct(id,model,Actor,ct); return Ok(await repository.Product(id,ct)); }

    [HttpDelete("{id:int}")]
    [Authorize(Roles=Roles.ProductManager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) { CheckId(id); await repository.DeleteProduct(id,Actor,ct); return NoContent(); }
}
