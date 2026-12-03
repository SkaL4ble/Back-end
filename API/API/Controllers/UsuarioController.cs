using API.Applications.Services.UsuarioServices;
using API.DTOs.UsuarioDto;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly UsuarioService _service;
        
        public UsuarioController(UsuarioService service)
        {
            _service = service;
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