using API.Applications.Services.GameficacaoServices;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/funcionarios-gameficacao")]
//[Authorize]
public class GameficacaoController : ControllerBase
{
    private readonly GameficacaoService _service;

    public GameficacaoController(GameficacaoService service)
    {
        _service = service;
    }

    [HttpGet("{usuarioId}")]
    public async Task<IActionResult> ListarPorFuncionario(Guid usuarioId, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _service.ListarPorFuncionarioAsync(usuarioId, cancellationToken);

            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
                ? NotFound(ex.Message)
                : BadRequest(ex.Message);
        }
    }
}
