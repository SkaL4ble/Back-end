using API.Applications.Services.TicketService;
using API.Applications.Services.TicketServices;
using API.DTOs.TicketDto;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TicketController : ControllerBase
    {
        private const string PerfilTechLead = "Tech Lead";

        private readonly TicketService _service;

        public TicketController(TicketService service)
        {
            _service = service;
        }

        // ================================= AUTORIZACAO =================================

        private bool EhTechLead => User.IsInRole(PerfilTechLead);

        private Guid? ObterUsuarioLogadoId() =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        // Tech Lead passa direto; os demais só acessam tickets de projetos em que participam
        private async Task<ActionResult?> BloquearSeSemAcessoAoTicketAsync(int ticketId, CancellationToken cancellationToken)
        {
            if (EhTechLead) return null;

            var usuarioId = ObterUsuarioLogadoId();
            if (!usuarioId.HasValue) return Forbid();

            Guid projetoId;
            try
            {
                projetoId = await _service.ObterProjetoIdDoTicketAsync(ticketId, cancellationToken);
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }

            return await _service.UsuarioParticipaDoProjetoAsync(usuarioId.Value, projetoId, cancellationToken)
                ? null
                : Forbid();
        }

        private async Task<ActionResult?> BloquearSeSemParticipacaoNoProjetoAsync(Guid projetoId, CancellationToken cancellationToken)
        {
            if (EhTechLead) return null;

            var usuarioId = ObterUsuarioLogadoId();
            if (!usuarioId.HasValue) return Forbid();

            return await _service.UsuarioParticipaDoProjetoAsync(usuarioId.Value, projetoId, cancellationToken)
                ? null
                : Forbid();
        }

        // Recorte de projetos permitidos para as listagens que não filtram por projeto
        private async Task<List<ListarTicketDto>?> RecortarPorProjetosPermitidosAsync(
            List<ListarTicketDto> tickets, CancellationToken cancellationToken)
        {
            if (EhTechLead) return tickets;

            var usuarioId = ObterUsuarioLogadoId();
            if (!usuarioId.HasValue) return null;

            var permitidos = await _service.ListarProjetoIdsDoUsuarioAsync(usuarioId.Value, cancellationToken);

            return tickets.Where(ticket => permitidos.Contains(ticket.ProjetoId)).ToList();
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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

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
                if (dto is not null)
                {
                    var bloqueio = await BloquearSeSemParticipacaoNoProjetoAsync(dto.ProjetoId, cancellationToken);
                    if (bloqueio is not null) return bloqueio;
                }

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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

                await _service.TransferirResponsavelAsync(id, usuarioId, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Pede a transferência do ticket para outro colaborador
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="dto">Usuário de destino e motivo (opcional)</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Pedido de transferência registrado</response>
        /// <response code="400">Dados inválidos ou ticket não pode ser transferido</response>
        [HttpPatch("{id:int}/transferencia")]
        public async Task<ActionResult> SolicitarTransferencia(int id, SolicitarTransferenciaDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

                // Só o responsável atual ou um Tech Lead podem pedir a transferência
                if (!EhTechLead)
                {
                    var usuarioId = ObterUsuarioLogadoId();
                    if (!usuarioId.HasValue) return Forbid();

                    var responsavelId = await _service.ObterResponsavelIdAsync(id, cancellationToken);
                    if (responsavelId != usuarioId) return Forbid();
                }

                await _service.SolicitarTransferenciaAsync(id, dto, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Aprova a transferência pendente de um ticket
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Transferência aprovada</response>
        /// <response code="400">Ticket não possui transferência pendente</response>
        [HttpPatch("{id:int}/transferencia/aprovar")]
        [Authorize(Roles = PerfilTechLead)]
        public async Task<ActionResult> AprovarTransferencia(int id, CancellationToken cancellationToken)
        {
            try
            {
                await _service.AprovarTransferenciaAsync(id, cancellationToken);
                return NoContent();
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Recusa a transferência pendente de um ticket
        /// </summary>
        /// <param name="id">ID do ticket</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição</param>
        /// <response code="204">Transferência recusada</response>
        /// <response code="400">Ticket não possui transferência pendente</response>
        [HttpPatch("{id:int}/transferencia/recusar")]
        [Authorize(Roles = PerfilTechLead)]
        public async Task<ActionResult> RecusarTransferencia(int id, CancellationToken cancellationToken)
        {
            try
            {
                await _service.RecusarTransferenciaAsync(id, cancellationToken);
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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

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
                var bloqueio = await BloquearSeSemAcessoAoTicketAsync(id, cancellationToken);
                if (bloqueio is not null) return bloqueio;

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
                filtro ??= new FiltroTicketDto();

                if (!EhTechLead)
                {
                    var usuarioId = ObterUsuarioLogadoId();
                    if (!usuarioId.HasValue) return Forbid();

                    var projetosPermitidos = await _service.ListarProjetoIdsDoUsuarioAsync(
                        usuarioId.Value, cancellationToken);

                    if (filtro.ProjetoId.HasValue &&
                        !projetosPermitidos.Contains(filtro.ProjetoId.Value))
                    {
                        return Forbid();
                    }

                    return Ok(await _service.ListarTicketsAsync(
                        filtro, projetosPermitidos, cancellationToken));
                }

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
                var tickets = await _service.ListarTicketsPorPeriodoAsync(dataInicio, dataFim, cancellationToken);
                var recortados = await RecortarPorProjetosPermitidosAsync(tickets, cancellationToken);

                if (recortados is null) return Forbid();
                return Ok(recortados);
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
                var tickets = await _service.ListarTicketsPrazoAsync(filtro, dentroDoPrazo, cancellationToken);
                var recortados = await RecortarPorProjetosPermitidosAsync(tickets, cancellationToken);

                if (recortados is null) return Forbid();
                return Ok(recortados);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}