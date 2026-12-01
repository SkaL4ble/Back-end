using API.Applications.Services;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MetricaController : ControllerBase
    {
        private readonly MetricaService _service;

        public MetricaController(
            MetricaService service)
        {
            _service = service;
        }

        [HttpPost("fechar-trimestre")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<IActionResult> FecharTrimestre(
            CancellationToken cancellationToken)
        {
            await _service.FecharTrimestreAsync(
                DateTime.UtcNow,
                cancellationToken);

            return NoContent();
        }

        //[Authorize]
        [HttpGet("{usuarioId:guid}")]
        public async Task<IActionResult>
        ObterMetricasPorFuncionario(Guid usuarioId, CancellationToken cancellationToken)
        {
            //if (!PodeConsultar(usuarioId))
            //{
            //    return Forbid();
            //}

            try
            {
                var metricas = await _service.ObterMetricasPorFuncionarioAsync(
                    usuarioId,
                    cancellationToken);
                return Ok(metricas);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Authorize]
        [HttpGet("{usuarioId:guid}/historico")]
        public async Task<IActionResult> ListarHistorico(
            Guid usuarioId,
            [FromQuery] DateTime? periodoInicio,
            [FromQuery] DateTime? periodoFim,
            CancellationToken cancellationToken)
        {
            if (!PodeConsultar(usuarioId))
            {
                return Forbid();
            }

            try
            {
                var historico = await _service.ListarHistoricoAsync(
                    usuarioId,
                    periodoInicio,
                    periodoFim,
                    cancellationToken);

                return Ok(historico);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        private bool PodeConsultar(Guid usuarioId)
        {
            if (User.IsInRole("Tech Lead"))
            {
                return true;
            }

            string? usuarioAutenticado = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return Guid.TryParse(usuarioAutenticado, out Guid idAutenticado)
                && idAutenticado == usuarioId;
        }
    }
}
