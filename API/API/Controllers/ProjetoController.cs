using API.Applications.Services.ProjetoService;
using API.Applications.Services.ProjetoServices;
using API.Applications.Services.GitHubServices;
using API.DTOs.ProjetoDto;
using API.DTOs.GitHubDto;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using API.Applications.Services.TecnologiaServices;
using API.DTOs.PaginanaoDto;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProjetoController : ControllerBase
    {
        private readonly ProjetoService _service;
        private readonly TecnologiaService _tecnologiaService;

        public ProjetoController(ProjetoService service, TecnologiaService tecnologiaService)
        {
            _service = service;
            _tecnologiaService = tecnologiaService;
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
                return Ok(await _tecnologiaService.SincronizarProjetoAsync(id, cancellationToken));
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

        //========================================= CRUD =========================================

        /// <summary>
        /// Retorna um projeto por ID
        /// </summary>
        /// <param name="id">ID do projeto</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <returns>O projeto encontrado</returns>
        /// <response code="200">Retorna o projeto</response>
        /// <response code="404">Projeto não encontrado</response>
        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<ListarProjetoDto>> ObterPorId(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var projeto = await _service.ObterPorIdAsync(id, cancellationToken);

                if (!User.IsInRole("Tech Lead"))
                {
                    var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (!Guid.TryParse(claimUsuarioId, out var usuarioId) || usuarioId == Guid.Empty)
                        return Forbid();

                    var participaDoProjeto = projeto.AutorId == usuarioId ||
                        projeto.UsuariosId.Contains(usuarioId);

                    if (!participaDoProjeto)
                        throw new DomainException("Projeto não encontrado");
                }

                return Ok(projeto);
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status499ClientClosedRequest);
            }
        }

        /// <summary>
        /// Adiciona um projeto
        /// </summary>
        /// <param name="dto">Dados do novo projeto</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="201">Projeto criado com sucesso</response>
        /// <response code="400">Dados inválidos ou projeto já existente</response>
        [HttpPost]
        [Consumes("multipart/form-data")]
        [Authorize]
        public async Task<IActionResult> Adicionar([FromForm] CriarProjetoDto dto, CancellationToken cancellationToken)
        {
            try
            {
                await PreencherDocumentacoesEnviadasComoJsonAsync(dto, cancellationToken);

                var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(claimUsuarioId, out var autorId) || autorId == Guid.Empty)
                    throw new DomainException("Usuário autenticado não identificado");

                var projetoCriado = await _service.AdicionarProjetoAsync(dto, autorId, cancellationToken);
                return CreatedAtAction(nameof(ObterPorId), new { id = projetoCriado.ProjetoId }, projetoCriado);
            }
            catch (DomainException ex)
            {
                return ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(ex.Message)
                    : BadRequest(ex.Message);
            }
        }

        private async Task PreencherDocumentacoesEnviadasComoJsonAsync(
            CriarProjetoDto dto,
            CancellationToken cancellationToken)
        {
            // Com Documentacoes[0] o model binder já preenche a lista.
            // Este tratamento cobre clientes que enviam um único campo
            // Documentacoes contendo a lista JSON.
            if (dto.Documentacoes is { Count: > 0 } || !Request.HasFormContentType)
                return;

            var formulario = await Request.ReadFormAsync(cancellationToken);
            var valor = formulario["Documentacoes"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(valor))
                return;

            try
            {
                dto.Documentacoes = JsonSerializer.Deserialize<List<string>>(
                    valor,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<string>();
            }
            catch (JsonException)
            {
                throw new DomainException(
                    "O campo Documentacoes deve conter uma lista JSON válida.");
            }
        }

        /// <summary>
        /// Atualiza um projeto
        /// </summary>
        /// <param name="id">ID do projeto a ser atualizado</param>
        /// <param name="dto">Novos dados do projeto</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Projeto atualizado com sucesso</response>
        /// <response code="400">Dados inválidos, projeto não encontrado ou já existente</response>
        [HttpPut("{id}")]
        [Consumes("multipart/form-data")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> Atualizar(Guid id, [FromForm] CriarProjetoDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(claimUsuarioId, out var autorId) || autorId == Guid.Empty)
                    throw new DomainException("Usuário autenticado não identificado");
                await _service.AtualizarAsync(id, dto, autorId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(ex.Message)
                    : BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Deleta um projeto
        /// </summary>
        /// <param name="id">ID do projeto a ser deletado</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Projeto deletado com sucesso</response>
        /// <response code="400">Projeto não encontrado ou possui tickets vinculados</response>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> Deletar(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                await _service.RemoverAsync(id, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(ex.Message)
                    : BadRequest(ex.Message);
            }
        }

        // ========================================= LISTAR =========================================

        /// <summary>
        /// Lista os projetos
        /// </summary>
        /// <returns>Todos os projetos cadastrados</returns>
        /// <response code="200">Retorna todos os projetos do banco</response>
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<RespostaPaginadaDto<ListarProjetoDto>>> Listar(
            [FromQuery] FiltroProjetoDto filtro, CancellationToken cancellationToken)
        {
            try
            {
                if (User.IsInRole("Tech Lead"))
                    return Ok(await _service.ListarProjetosAsync(filtro, cancellationToken));

                var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(claimUsuarioId, out var usuarioId) || usuarioId == Guid.Empty)
                    return Forbid();

                return Ok(await _service.ListarProjetosDoUsuarioAsync(usuarioId, filtro, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status499ClientClosedRequest);
            }
        }

        /// <summary>
        /// Lista os projetos fora do prazo
        /// </summary>
        /// <returns>Projetos fora do prazo</returns>
        /// <response code="200">Retorna os projetos fora do prazo</response>
        [HttpGet("fora-do-prazo")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult<List<ListarProjetoDto>>> ListarProjetosForaDoPrazo(
            [FromQuery] FiltroProjetoDto filtro, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ListarProjetosForaDoPrazoAsync(filtro, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Lista os projetos dentro do prazo
        /// </summary>
        /// <returns>Projetos dentro do prazo</returns>
        /// <response code="200">Retorna os projetos dentro do prazo</response>
        [HttpGet("dentro-do-prazo")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult<List<ListarProjetoDto>>> ListarProjetosDentroDoPrazo(
            [FromQuery] FiltroProjetoDto filtro, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ListarProjetosDentroDoPrazoAsync(filtro, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // ========================================= FUNCOES =========================================

        [HttpGet("{id}/link-repositorio")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult<string?>> ObterLinkRepositorio(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ObterLinkRepositorioPorIdAsync(id, cancellationToken));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpPatch("{projetoId}/associar-usuario/{usuarioId}")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> AssociarUsuario(Guid projetoId, Guid usuarioId, CancellationToken cancellationToken)
        {
            try
            {
                await _service.AssociarUsuarioAoProjetoAsync(projetoId, usuarioId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPatch("{projetoId}/desassociar-usuario/{usuarioId}")]
        [Authorize(Roles = "Tech Lead")]
        public async Task<ActionResult> DesassociarUsuario(Guid projetoId, Guid usuarioId, CancellationToken cancellationToken)
        {
            try
            {
                await _service.DesassociarUsuarioDoProjetoAsync(projetoId, usuarioId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
