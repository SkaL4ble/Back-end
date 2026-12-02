using API.Applications.Services.TicketService;
using API.Applications.Services.TicketServices;
using API.DTOs.TicketDto;
using API.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TicketController : ControllerBase
    {
        private readonly TicketService _service;

        public TicketController(TicketService service)
        {
            _service = service;
        }

        // ================================= CRUD =================================

        /// <summary>
        /// Retorna um ticket por ID
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <returns>O ticket encontrado</returns>
        /// <response code="200">Retorna o ticket</response>
        /// <response code="404">Ticket não encontrado</response>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ListarTicketDto>> ObterPorId(int id, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ObterPorIdAsync(id, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Adiciona um ticket
        /// </summary>
        /// <param name="dto">Dados do novo ticket</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="201">Ticket criado com sucesso</response>
        /// <response code="400">Dados inválidos ou relacionamento não encontrado</response>
        [HttpPost]
        public async Task<ActionResult> Adicionar(CriarTicketDto dto, CancellationToken cancellationToken)
        {
            try
            {
                await _service.AdicionarTicketAsync(dto, cancellationToken);
                return StatusCode(StatusCodes.Status201Created);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Atualiza um ticket
        /// </summary>
        /// <param name="id">ID do ticket a ser atualizado</param>
        /// <param name="dto">Novos dados do ticket</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Ticket atualizado com sucesso</response>
        /// <response code="400">Dados inválidos, ticket não encontrado ou relacionamento não encontrado</response>
        [HttpPut("{id:int}")]
        public async Task<ActionResult> Atualizar(int id, AtualizarTicketDto dto, CancellationToken cancellationToken)
        {
            try
            {
                await _service.AtualizarAsync(id, dto, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Deleta um ticket
        /// </summary>
        /// <param name="id">ID do ticket a ser deletado</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Ticket deletado com sucesso</response>
        /// <response code="404">Ticket não encontrado</response>
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Deletar(int id, CancellationToken cancellationToken)
        {
            try
            {
                await _service.DeletarAsync(id, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        // ================================ FUNCOES =================================

        /// <summary>
        /// Muda o status de um ticket
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="statusTicketId">ID do novo status</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Status do ticket alterado com sucesso</response>
        /// <response code="400">Ticket ou status não encontrado, ou ticket já está com este status</response>
        [HttpPatch("{id:int}/status/{statusTicketId:int}")]
        public async Task<ActionResult> MudarEstadoTicket(int id, int statusTicketId, CancellationToken cancellationToken)
        {
            try
            {
                await _service.MudarEstadoTicketAsync(id, statusTicketId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Transfere a responsabilidade de um ticket para outro usuário
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="usuarioId">ID do novo usuário responsável</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Responsável transferido com sucesso</response>
        /// <response code="400">Ticket ou usuário não encontrado, ou usuário já é o responsável</response>
        [HttpPatch("{id:int}/responsavel/{usuarioId:guid}")]
        public async Task<ActionResult> TransferirResponsavel(int id, Guid usuarioId, CancellationToken cancellationToken)
        {
            try
            {
                await _service.TransferirResponsavelAsync(id, usuarioId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Adiciona um colaborador a um ticket
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="usuarioId">ID do usuário a ser adicionado como colaborador</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Colaborador adicionado com sucesso</response>
        /// <response code="400">Ticket ou usuário não encontrado, ou usuário já é colaborador</response>
        [HttpPost("{id:int}/colaboradores/{usuarioId:guid}")]
        public async Task<ActionResult> AdicionarColaborador(int id, Guid usuarioId, CancellationToken cancellationToken)
        {
            try
            {
                await _service.AdicionarColaboradorAsync(id, usuarioId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Remove um colaborador de um ticket
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="usuarioId">ID do usuário a ser removido dos colaboradores</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Colaborador removido com sucesso</response>
        /// <response code="400">Ticket não encontrado ou usuário não é colaborador</response>
        [HttpDelete("{id:int}/colaboradores/{usuarioId:guid}")]
        public async Task<ActionResult> RemoverColaborador(int id, Guid usuarioId, CancellationToken cancellationToken)
        {
            try
            {
                await _service.RemoverColaboradorAsync(id, usuarioId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // ================================ LISTAGEM =================================

        /// <summary>
        /// Lista os tickets
        /// </summary>
        /// <returns>Todos os tickets cadastrados</returns>
        /// <response code="200">Retorna todos os tickets do banco</response>
        [HttpGet]
        public async Task<ActionResult<List<ListarTicketDto>>> Listar(
            [FromQuery] FiltroTicketDto filtro, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ListarTicketsAsync(filtro, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Lista os tickets criados em um período
        /// </summary>
        /// <param name="dataInicio">Data inicial do período (query string)</param>
        /// <param name="dataFim">Data final do período (query string)</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <returns>Os tickets criados no período</returns>
        /// <response code="200">Retorna os tickets criados no período</response>
        /// <response code="400">Data de início maior que a data de fim</response>
        [HttpGet("Periodo")]
        public async Task<ActionResult<List<ListarTicketDto>>> ListarPorPeriodo(
            [FromQuery] DateTime dataInicio, [FromQuery] DateTime dataFim, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ListarTicketsPorPeriodoAsync(dataInicio, dataFim, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("Prazo/{dentroDoPrazo}")]
        public async Task<ActionResult<List<ListarTicketDto>>> ListarPrazo(
            [FromQuery] FiltroTicketForaOuDentro filtro, bool dentroDoPrazo, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _service.ListarTicketsPrazoAsync(filtro, dentroDoPrazo, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}