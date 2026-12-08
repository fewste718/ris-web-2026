using backend.Dtos;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Dispatcher))]
[Route("api/users")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
public sealed class UsersController(IReferenceDataService references) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EngineerResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EngineerResponse>>> GetEngineers(
        [FromQuery] string? role = null, CancellationToken cancellationToken = default)
    {
        // Один пустой или повторённый параметр должен отличаться от отсутствующего.
        var roles = Request.Query.TryGetValue(nameof(role), out var values) ? values.ToArray() : null;
        return Ok(await references.GetEngineers(roles, cancellationToken));
    }
}
