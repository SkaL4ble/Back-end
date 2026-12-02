using API.Applications.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/funcionarios-gameficacao")]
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
        var resultado = await _service.ListarPorFuncionarioAsync(usuarioId, cancellationToken);

        return Ok(resultado);
    }
}