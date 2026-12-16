using ChildProduct.Server.Data;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

public sealed class HealthController : ApiController
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Get() => Ok(new { Status="ok", Application="ChildProduct.Server" });

    [HttpGet("database")]
    [Authorize(Roles=Roles.Admin)]
    public async Task<IActionResult> Database([FromServices] SqlRepository repository, CancellationToken ct)
    {
        var missing=await repository.MissingTables(ct);
        return missing.Count==0 ? Ok(new { Status="ok",Database="ChildProductDB" }) : StatusCode(503,new { Status="schema missing",Database="ChildProductDB",MissingTables=missing,Detail="В базе ChildProductDB отсутствуют таблицы. Выполните database/01_CreateDatabase.sql целиком в SSMS, затем database/02_SeedData.sql и database/AddClientsModule.sql.",Code="database_schema_missing" });
    }
}
