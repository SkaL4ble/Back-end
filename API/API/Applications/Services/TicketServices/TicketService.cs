using API.Applications.Conversoes.ConversoesDeDto.ConversoesTicketDto;
using API.Applications.Services.GameficacaoServices;
using API.Applications.Services.MetricasServices;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.TicketDto;
using API.Exceptions;
using API.Interfaces.TicketInterfaces;

namespace API.Applications.Services.TicketServices;

public class TicketService
{
    private const int PrioridadeMinima = 1;
    private const int PrioridadeMaxima = 3;

    private readonly ITicketRepository _repository;
    private readonly GameficacaoService _gameficacaoService;
    private readonly MetricasService _metricaService;
    private readonly ValidacoesGerais _validacoes;

    public TicketService(ITicketRepository repository, MetricasService metricaService, ValidacoesGerais validacoes, GameficacaoService gameficacaoService)
    {
        _repository = repository;
        _metricaService = metricaService;
        _validacoes = validacoes;
        _gameficacaoService = gameficacaoService;
    }

    //================================= VALIDAÇÕES ==========================================
    private async Task<Ticket> BuscarOuFalharAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new DomainException("O ID do ticket deve ser maior que zero");

        return await _repository.ObterPorIdAsync(id, cancellationToken)
            ?? throw new DomainException("Ticket não encontrado");
    }

    private async Task<Ticket> BuscarAtivoOuFalharAsync(int id, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(id, cancellationToken);
        if (!ticket.Ativo)
            throw new DomainException("Ticket não encontrado");

        return ticket;
    }

    private static void ValidarPrioridade(int prioridade)
    {
        if (prioridade < PrioridadeMinima || prioridade > PrioridadeMaxima)
            throw new DomainException($"A prioridade deve estar entre {PrioridadeMinima} e {PrioridadeMaxima}");
    }

    private static void ValidarDatas(DateTime dataCriacao, DateTime? prazo, DateTime? entrega)
    {
        if (prazo.HasValue && prazo.Value < dataCriacao)
            throw new DomainException("A data de prazo não pode ser anterior à data de criação");
        if (entrega.HasValue && entrega.Value < dataCriacao)
            throw new DomainException("A data de entrega não pode ser anterior à data de criação");
    }

    private async Task ValidarRelacionamentosAsync(Guid projetoId, int tipoTicketId,
        int statusTicketId, Guid? usuarioResponsavel, CancellationToken cancellationToken = default)
    {
        _validacoes.ValidarProjeto(projetoId);
        _validacoes.ValidarTipoTicket(tipoTicketId);
        _validacoes.ValidarStatusTicket(statusTicketId);

        if (usuarioResponsavel.HasValue)
        {
            _validacoes.ValidarUsuario(usuarioResponsavel);
            if (!await _repository.UsuarioParticipaDoProjetoAsync(usuarioResponsavel.Value, projetoId, cancellationToken))
            {
                throw new DomainException("Usuario nao participa do projeto");
            }
        }
    }

    private static List<ListarTicketDto> ParaDtos(IEnumerable<Ticket> tickets) =>
        tickets.Select(ConversaoTicket.ConverterParaDto).ToList();

    //========================================= CRUD =========================================
    public async Task<ListarTicketDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarAtivoOuFalharAsync(id, cancellationToken);
        return ConversaoTicket.ConverterParaDto(ticket);
    }

    public async Task AdicionarTicketAsync(CriarTicketDto dto, CancellationToken cancellationToken = default)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do ticket.");
        var nome = _validacoes.NormalizarNome(dto.NomeTicket);

        ValidarPrioridade(dto.Prioridade);
        await ValidarRelacionamentosAsync(dto.ProjetoId, dto.TipoTicketId,
            dto.StatusTicketId, dto.UsuarioResponsavel, cancellationToken);

        var agora = DateTime.UtcNow;
        ValidarDatas(agora, dto.DataPrazo, null);

        var ticket = new Ticket
        {
            NomeTicket = nome,
            Prioridade = dto.Prioridade,
            DataCriacao = agora,
            DataPrazo = dto.DataPrazo,
            DataEntrega = null,
            Ativo = true,
            UsuarioResponsavel = dto.UsuarioResponsavel,
            ProjetoId = dto.ProjetoId,
            TipoTicketId = dto.TipoTicketId,
            StatusTicketId = dto.StatusTicketId
        };

        string status = await _repository.PegarNomeStatusTicketAsync(dto.StatusTicketId, cancellationToken);
        await _repository.AdicionarTicketAsync(ticket, cancellationToken);

        if (GameficacaoService.EhStatusConcluido(status))
        {
            await _metricaService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);
        }
        else
        {
            await _metricaService.RegistrarTicketAtribuidoAsync(ticket, cancellationToken);
        }
    }

    public async Task AtualizarAsync(int id, AtualizarTicketDto dto, CancellationToken cancellationToken = default)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do ticket.");
        var ticket = await BuscarAtivoOuFalharAsync(id, cancellationToken);
        var estavaConcluido = GameficacaoService.EhStatusConcluido(
            await _repository.PegarNomeStatusTicketAsync(ticket.StatusTicketId, cancellationToken));
        var statusNovo = await _repository.PegarNomeStatusTicketAsync(dto.StatusTicketId, cancellationToken);
        var nome = _validacoes.NormalizarNome(dto.NomeTicket);

        ValidarPrioridade(dto.Prioridade);
        await ValidarRelacionamentosAsync(dto.ProjetoId, dto.TipoTicketId,
            dto.StatusTicketId, dto.UsuarioResponsavel, cancellationToken);
        ValidarDatas(ticket.DataCriacao, dto.DataPrazo, dto.DataEntrega);

        if (estavaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket, cancellationToken);

        ConversaoTicket.AplicarAtualizacao(ticket, dto);

        var estaConcluido = GameficacaoService.EhStatusConcluido(statusNovo);

        if (estaConcluido && !ticket.DataEntrega.HasValue)
            ticket.DataEntrega = DateTime.UtcNow;

        if (!estavaConcluido && estaConcluido)
        {
            await _metricaService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);
        }

        if (estaConcluido)
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);

        await _repository.AtualizarTicketAsync(ticket, cancellationToken);
    }

    public async Task DeletarAsync(int id, CancellationToken cancellationToken = default)
    {
        // Ticket já inativo (ou inexistente) => 404, o que torna o DELETE repetido previsível.
        var ticket = await BuscarAtivoOuFalharAsync(id, cancellationToken);
        await _repository.DeletarTicketAsync(ticket, cancellationToken);
    }

    //==================================== FUNCOES ====================================
    public async Task MudarEstadoTicketAsync(int ticketId, int statusTicketId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(ticketId, cancellationToken);

        _validacoes.ValidarStatusTicket(statusTicketId);

        if (!ticket.Ativo)
            throw new DomainException("Não é possível alterar um ticket inativo");

        if (ticket.StatusTicketId == statusTicketId)
            throw new DomainException("O ticket já está com este status");

        var estavaConcluido = GameficacaoService.EhStatusConcluido(
            await _repository.PegarNomeStatusTicketAsync(ticket.StatusTicketId, cancellationToken));
        var estaConcluido = GameficacaoService.EhStatusConcluido(
            await _repository.PegarNomeStatusTicketAsync(statusTicketId, cancellationToken));

        if (estavaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket, cancellationToken);

        ticket.StatusTicketId = statusTicketId;

        if (estaConcluido && !ticket.DataEntrega.HasValue)
            ticket.DataEntrega = DateTime.UtcNow;
        else if (!estaConcluido)
            ticket.DataEntrega = null;

        if (!estavaConcluido && estaConcluido)
        {
            await _metricaService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);
        }

        if (estaConcluido)
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);

        await _repository.AtualizarTicketAsync(ticket, cancellationToken);
    }

    public async Task TransferirResponsavelAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(ticketId, cancellationToken);
        if (!ticket.Ativo)
            throw new DomainException("Não é possível transferir um ticket inativo");

        _validacoes.ValidarUsuario(usuarioId);

        if (!await _repository.UsuarioParticipaDoProjetoAsync(usuarioId, ticket.ProjetoId, cancellationToken))
        {
            throw new DomainException("Usuario nao participa do projeto");
        }

        var estaConcluido = GameficacaoService.EhStatusConcluido(
            await _repository.PegarNomeStatusTicketAsync(ticket.StatusTicketId, cancellationToken));

        if (estaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket, cancellationToken);

        await _repository.TransferirResponsavelAsync(ticketId, usuarioId, cancellationToken);
        ticket.UsuarioResponsavel = usuarioId;

        if (estaConcluido)
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket, cancellationToken);
    }

    public async Task AdicionarColaboradorAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(ticketId, cancellationToken);
        if (!ticket.Ativo)
            throw new DomainException("Não é possível adicionar colaborador a um ticket inativo");

        _validacoes.ValidarUsuario(usuarioId);

        if (await _repository.UsuarioParticipaDoTicketAsync(usuarioId, ticketId, cancellationToken))
        {
            throw new DomainException("Usuário já está no ticket");
        }

        if (!await _repository.UsuarioParticipaDoProjetoAsync(usuarioId, ticket.ProjetoId, cancellationToken))
        {
            throw new DomainException("Usuario nao participa do projeto");
        }

        if (await _repository.ColaboradorExisteAsync(ticketId, usuarioId, cancellationToken))
            throw new DomainException("Este usuário já é colaborador do ticket");

        await _repository.AdicionarColaboradorAsync(ticketId, usuarioId, cancellationToken);
    }

    public async Task RemoverColaboradorAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        await BuscarOuFalharAsync(ticketId, cancellationToken);

        // Sem ValidarUsuario: um colaborador que foi desativado ainda precisa poder ser removido.
        if (!await _repository.ColaboradorExisteAsync(ticketId, usuarioId, cancellationToken))
            throw new DomainException("Este usuário não é colaborador deste ticket");

        await _repository.RemoverColaboradorAsync(ticketId, usuarioId, cancellationToken);
    }

    //============================== LISTAGEM =================================
    public async Task<List<ListarTicketDto>> ListarTicketsAsync(
        FiltroTicketDto filtro, CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroTicketDto();
        if (filtro.DataInicio.HasValue &&
            filtro.DataFim.HasValue &&
            filtro.DataInicio.Value > filtro.DataFim.Value)
        {
            throw new DomainException(
                "A data de início não pode ser maior que a data de fim");
        }

        if (filtro.ProjetoId.HasValue) _validacoes.ValidarProjeto(filtro.ProjetoId);
        if (filtro.UsuarioId.HasValue) _validacoes.ValidarUsuario(filtro.UsuarioId);
        if (filtro.TipoTicketId.HasValue) _validacoes.ValidarTipoTicket(filtro.TipoTicketId);
        if (filtro.StatusTicketId.HasValue) _validacoes.ValidarStatusTicket(filtro.StatusTicketId);

        if (filtro.Prioridade.HasValue)
        {
            ValidarPrioridade(filtro.Prioridade.Value);
        }

        var tickets = await _repository.ListarTicketsAsync(filtro, cancellationToken);

        return ParaDtos(tickets);
    }

    public async Task<List<ListarTicketDto>> ListarTicketsPorPeriodoAsync(DateTime dataInicio, DateTime dataFim, CancellationToken cancellationToken = default)
    {
        if (dataInicio > dataFim)
            throw new DomainException("A data de início não pode ser maior que a data de fim");

        var tickets = await _repository.ListarTicketsPorPeriodoAsync(dataInicio, dataFim, cancellationToken);
        return ParaDtos(tickets);
    }

    public async Task<List<ListarTicketDto>> ListarTicketsPrazoAsync(FiltroTicketForaOuDentro filtro, bool dentroDoPrazo, CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroTicketForaOuDentro();
        if (dentroDoPrazo)
        {
            if (filtro.ProjetoId != Guid.Empty) _validacoes.ValidarProjeto(filtro.ProjetoId);
            if (filtro.UsuarioId != Guid.Empty) _validacoes.ValidarUsuario(filtro.UsuarioId);

            var tickets = await _repository.ListarTicketsDentroDoPrazoAsync(filtro, cancellationToken);
            return ParaDtos(tickets);
        }
        else
        {
            if (filtro.ProjetoId != Guid.Empty) _validacoes.ValidarProjeto(filtro.ProjetoId);
            if (filtro.UsuarioId != Guid.Empty) _validacoes.ValidarUsuario(filtro.UsuarioId);

            var tickets = await _repository.ListarTicketsForaDoPrazoAsync(filtro, cancellationToken);
            return ParaDtos(tickets);
        }
    }
}