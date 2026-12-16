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
    public async Task<IActionResult> Database([FromServices] SqlRepository repository, CancellationToken ct) => await repository.DatabaseHealthy(ct) ? Ok(new { Status="ok",Database="ChildProductDB" }) : StatusCode(503,new { Status="schema missing" });
}
