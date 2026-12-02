using API.Applications.Conversoes.ConversoesDeDto;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.TicketDto;
using API.Exceptions;
using API.Interfaces;

namespace API.Applications.Services;

public class TicketService
{
    private const int PrioridadeMinima = 1;
    private const int PrioridadeMaxima = 3;

    private readonly ITicketRepository _repository;
    private readonly GameficacaoService _gameficacaoService;
    private readonly MetricaService _metricaService;
    private readonly ValidacoesGerais _validacoes;

    public TicketService(ITicketRepository repository, MetricaService metricaService, ValidacoesGerais validacoes, GameficacaoService gameficacaoService)
    {
        _repository = repository;
        _metricaService = metricaService;
        _validacoes = validacoes;
        _gameficacaoService = gameficacaoService;
    }

    //================================= VALIDAÇÕES ==========================================
    private Ticket BuscarOuFalhar(int id)
    {
        if (id <= 0)
            throw new DomainException("O ID do ticket deve ser maior que zero");

        return _repository.ObterPorId(id)
            ?? throw new DomainException("Ticket não encontrado");
    }
    private Ticket BuscarAtivoOuFalhar(int id)
    {
        var ticket = BuscarOuFalhar(id);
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


    private void ValidarRelacionamentos(Guid projetoId, int tipoTicketId,
        int statusTicketId, Guid? usuarioResponsavel)
    {
        _validacoes.ValidarProjeto(projetoId);
        _validacoes.ValidarTipoTicket(tipoTicketId);
        _validacoes.ValidarStatusTicket(statusTicketId);

        if (usuarioResponsavel.HasValue)
        {
            _validacoes.ValidarUsuario(usuarioResponsavel);
            if (!_repository.UsuarioParticipaDoProjeto(usuarioResponsavel.Value, projetoId))
            {
                throw new DomainException("Usuario nao participa do projeto");
            }
        }
    }

    private static List<ListarTicketDto> ParaDtos(IEnumerable<Ticket> tickets) =>
        tickets.Select(ConversaoTicket.ConverterParaDto).ToList();

    //========================================= CRUD =========================================
    public ListarTicketDto ObterPorId(int id)
    {
        return ConversaoTicket.ConverterParaDto(BuscarAtivoOuFalhar(id));
    }

    public async Task AdicionarTicket(CriarTicketDto dto)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do ticket.");
        var nome = _validacoes.NormalizarNome(dto.NomeTicket);

        ValidarPrioridade(dto.Prioridade);
        ValidarRelacionamentos(dto.ProjetoId, dto.TipoTicketId,
            dto.StatusTicketId, dto.UsuarioResponsavel);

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
        string status = _repository.PegarNomeStatusTicket(dto.StatusTicketId);
        _repository.AdicionarTicket(ticket);

        if (GameficacaoService.EhStatusConcluido(status))
        {
            await _metricaService.RegistrarTicketConcluidoAsync(ticket);
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket);
        }
        else
            _metricaService.RegistrarTicketAtribuidoAsync(ticket);
    }

    public async Task Atualizar(int id, AtualizarTicketDto dto)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do ticket.");
        var ticket = BuscarAtivoOuFalhar(id);
        var estavaConcluido = GameficacaoService.EhStatusConcluido(
            _repository.PegarNomeStatusTicket(ticket.StatusTicketId));
        var statusNovo = _repository.PegarNomeStatusTicket(dto.StatusTicketId);
        var nome = _validacoes.NormalizarNome(dto.NomeTicket);

        ValidarPrioridade(dto.Prioridade);
        ValidarRelacionamentos(dto.ProjetoId, dto.TipoTicketId,
            dto.StatusTicketId, dto.UsuarioResponsavel);
        ValidarDatas(ticket.DataCriacao, dto.DataPrazo, dto.DataEntrega);

        if (estavaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket);

        ConversaoTicket.AplicarAtualizacao(ticket, dto);

        var estaConcluido = GameficacaoService.EhStatusConcluido(statusNovo);

        if (estaConcluido && !ticket.DataEntrega.HasValue)
            ticket.DataEntrega = DateTime.UtcNow;

        if (!estavaConcluido && estaConcluido)
        {
            await _metricaService.RegistrarTicketConcluidoAsync(ticket);
        }

        if (estaConcluido)
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket);

        _repository.AtualizarTicket(ticket);
    }

    public void Deletar(int id)
    {
        // Ticket já inativo (ou inexistente) => 404, o que torna o DELETE repetido previsível.
        var ticket = BuscarAtivoOuFalhar(id);
        _repository.DeletarTicket(ticket);
    }

    //==================================== FUNCOES ====================================
    public async Task MudarEstadoTicket(int ticketId, int statusTicketId)
    {
        var ticket = BuscarOuFalhar(ticketId);

        _validacoes.ValidarStatusTicket(statusTicketId);

        if (!ticket.Ativo)
            throw new DomainException("Não é possível alterar um ticket inativo");

        if (ticket.StatusTicketId == statusTicketId)
            throw new DomainException("O ticket já está com este status");

        var estavaConcluido = GameficacaoService.EhStatusConcluido(
            _repository.PegarNomeStatusTicket(ticket.StatusTicketId));
        var estaConcluido = GameficacaoService.EhStatusConcluido(
            _repository.PegarNomeStatusTicket(statusTicketId));

        if (estavaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket);

        ticket.StatusTicketId = statusTicketId;

        if (estaConcluido && !ticket.DataEntrega.HasValue)
            ticket.DataEntrega = DateTime.UtcNow;
        else if (!estaConcluido)
            ticket.DataEntrega = null;

        if (!estavaConcluido && estaConcluido)
        {
            await _metricaService.RegistrarTicketConcluidoAsync(ticket);
        }

        if (estaConcluido)
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket);
        _repository.AtualizarTicket(ticket);
    }

    public async Task TransferirResponsavel(int ticketId, Guid usuarioId)
    {
        var ticket = BuscarOuFalhar(ticketId);
        if (!ticket.Ativo)
            throw new DomainException("Não é possível transferir um ticket inativo");

        _validacoes.ValidarUsuario(usuarioId);

        if (!_repository.UsuarioParticipaDoProjeto(usuarioId, ticket.ProjetoId))
        {
            throw new DomainException("Usuario nao participa do projeto");
        }

        var estaConcluido = GameficacaoService.EhStatusConcluido(
            _repository.PegarNomeStatusTicket(ticket.StatusTicketId));

        if (estaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket);

        _repository.TransferirResponsavel(ticketId, usuarioId);
        ticket.UsuarioResponsavel = usuarioId;

        if (estaConcluido)
            await _gameficacaoService.RegistrarTicketConcluidoAsync(ticket);
    }

    public void AdicionarColaborador(int ticketId, Guid usuarioId)
    {
        var ticket = BuscarOuFalhar(ticketId);
        if (!ticket.Ativo)
            throw new DomainException("Não é possível adicionar colaborador a um ticket inativo");

        _validacoes.ValidarUsuario(usuarioId);

        if (_repository.UsuarioParticipaDoTicket(usuarioId, ticketId))
        {
            throw new DomainException("Usuário já está no ticket");
        }

        if (!_repository.UsuarioParticipaDoProjeto(usuarioId, ticket.ProjetoId))
        {
            throw new DomainException("Usuario nao participa do projeto");
        }

        if (_repository.ColaboradorExiste(ticketId, usuarioId))
            throw new DomainException("Este usuário já é colaborador do ticket");

        _repository.AdicionarColaborador(ticketId, usuarioId);
    }

    public void RemoverColaborador(int ticketId, Guid usuarioId)
    {
        BuscarOuFalhar(ticketId);

        // Sem ValidarUsuario: um colaborador que foi desativado ainda precisa poder ser removido.
        if (!_repository.ColaboradorExiste(ticketId, usuarioId))
            throw new DomainException("Este usuário não é colaborador deste ticket");

        _repository.RemoverColaborador(ticketId, usuarioId);
    }

    //============================== LISTAGEM =================================
    public List<ListarTicketDto> ListarTickets(
    FiltroTicketDto filtro)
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

        var tickets = _repository.ListarTickets(filtro);

        return ParaDtos(tickets);
    }

    public List<ListarTicketDto> ListarTicketsPorPeriodo(DateTime dataInicio, DateTime dataFim)
    {
        if (dataInicio > dataFim)
            throw new DomainException("A data de início não pode ser maior que a data de fim");

        return ParaDtos(_repository.ListarTicketsPorPeriodo(dataInicio, dataFim));
    }

    public List<ListarTicketDto> ListarTicketsPrazo(FiltroTicketForaOuDentro filtro, bool DentroDoPrazo)
    {
        filtro ??= new FiltroTicketForaOuDentro();
        if (DentroDoPrazo)
        {
            if (filtro.ProjetoId != Guid.Empty) _validacoes.ValidarProjeto(filtro.ProjetoId);
            if (filtro.UsuarioId != Guid.Empty) _validacoes.ValidarUsuario(filtro.UsuarioId);

            return ParaDtos(_repository.ListarTicketsDentroDoPrazo(filtro));
        }
        else
        {
            if (filtro.ProjetoId != Guid.Empty) _validacoes.ValidarProjeto(filtro.ProjetoId);
            if (filtro.UsuarioId != Guid.Empty) _validacoes.ValidarUsuario(filtro.UsuarioId);

            return ParaDtos(_repository.ListarTicketsForaDoPrazo(filtro));
        }
    }
}
