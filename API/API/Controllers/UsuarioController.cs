using API.Applications.Services.UsuarioServices;
using API.Applications.Services.GitHubServices;
using API.DTOs.GitHubDto;
using API.DTOs.UsuarioDto;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.Applications.Services.TecnologiaServices;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly UsuarioService _service;
        private readonly TecnologiaService _githubTecnologiaService;

        public UsuarioController(UsuarioService service, TecnologiaService githubTecnologiaService)
        {
            _service = service;
            _githubTecnologiaService = githubTecnologiaService;
        }

        [HttpPost("{id:guid}/tecnologias/sincronizar-github")]
        [Authorize(Roles = "Tech Lead")]
        [ProducesResponseType(typeof(GitHubTecnologiaSyncDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<GitHubTecnologiaSyncDto>> SincronizarTecnologiasGitHub(
            Guid id,
            CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _githubTecnologiaService.SincronizarUsuarioAsync(id, cancellationToken));
            }
            catch (DomainException ex)
            {
                return ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(ex.Message)
                    : BadRequest(ex.Message);
            }
            catch (GitHubApiException ex)
            {
                var statusCode = ex.LimiteAtingido
                    ? StatusCodes.Status429TooManyRequests
                    : ex.StatusCode == System.Net.HttpStatusCode.NotFound
                        ? StatusCodes.Status404NotFound
                        : StatusCodes.Status502BadGateway;
                return StatusCode(statusCode, ex.Message);
            }
        }

        [HttpGet]
        //[Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult<List<LerUsuarioDto>>> Listar([FromQuery] FiltroUsuarioDto filtro)
        {
            try
            {
                List<LerUsuarioDto> usuarios = await _service.ListarAsync(filtro);
                return Ok(usuarios);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("paginado")]
        public async Task<ActionResult> ListarPaginado([FromQuery] FiltroUsuarioDto filtro)
        {
            try
            {
                return Ok(await _service.ListarPaginadoAsync(filtro));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("{id}")]
        //[Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult<LerUsuarioDto>> BuscarPorId(Guid id)
        {
            try
            {
                LerUsuarioDto usuario = await _service.BuscarPorIdAsync(id);
                return Ok(usuario);
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpPost]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> Cadastrar(CriarUsuarioDto dto, CancellationToken cancellationToken)
        {
            try
            {
                await _service.CadastrarAsync(dto);
                return StatusCode(StatusCodes.Status201Created);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> Atualizar(AtualizarUsuarioDto dto, Guid id, CancellationToken cancellationToken)
        {
            try
            {
                await _service.AtualizarAsync(dto, id);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPatch("{id}/inativar")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> Inativar(Guid id)
        {
            try
            {
                await _service.InativarAsync(id);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
