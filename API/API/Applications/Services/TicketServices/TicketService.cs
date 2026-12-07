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

    // Seed do banco: 1=Concluido, 2=Em Andamento, 3=Pendente, 4=Transferencia
    private const int StatusTransferenciaId = 4;
    private const int StatusPendenteId = 3;
    private const int TamanhoMaximoDescricao = 500;
    private const int TamanhoMaximoMotivo = 255;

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

    private static string? NormalizarDescricao(string? descricao)
    {
        if (string.IsNullOrWhiteSpace(descricao))
            return null;

        var valor = descricao.Trim();
        if (valor.Length > TamanhoMaximoDescricao)
            throw new DomainException($"A descrição deve ter no máximo {TamanhoMaximoDescricao} caracteres");

        return valor;
    }

    private static string? NormalizarMotivo(string? motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return null;

        var valor = motivo.Trim();
        if (valor.Length > TamanhoMaximoMotivo)
            throw new DomainException($"O motivo deve ter no máximo {TamanhoMaximoMotivo} caracteres");

        return valor;
    }

    private static void LimparTransferencia(Ticket ticket)
    {
        ticket.TransferenciaParaUsuarioId = null;
        ticket.TransferenciaMotivo = null;
        ticket.TransferenciaStatusAnteriorId = null;
        ticket.TransferenciaSolicitadaEm = null;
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
            Descricao = NormalizarDescricao(dto.Descricao),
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
        _ = NormalizarDescricao(dto.Descricao);

        ValidarPrioridade(dto.Prioridade);
        await ValidarRelacionamentosAsync(dto.ProjetoId, dto.TipoTicketId,
            dto.StatusTicketId, dto.UsuarioResponsavel, cancellationToken);
        ValidarDatas(ticket.DataCriacao, dto.DataPrazo, dto.DataEntrega);

        // A coluna Transferência só pode ser alcançada pelo fluxo de pedido/aprovação
        if (dto.StatusTicketId == StatusTransferenciaId && !ticket.TransferenciaParaUsuarioId.HasValue)
            throw new DomainException("Use o pedido de transferência para mover o ticket para essa etapa");

        if (estavaConcluido)
            await _gameficacaoService.ReverterTicketConcluidoAsync(ticket, cancellationToken);

        ConversaoTicket.AplicarAtualizacao(ticket, dto);

        // Sair da coluna Transferência pela edição equivale a cancelar o pedido
        if (ticket.StatusTicketId != StatusTransferenciaId)
            LimparTransferencia(ticket);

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

    //================================= AUTORIZACAO ==================================

    public async Task<Guid> ObterProjetoIdDoTicketAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(ticketId, cancellationToken);
        return ticket.ProjetoId;
    }

    public async Task<bool> UsuarioParticipaDoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default) =>
        await _repository.UsuarioParticipaDoProjetoAsync(usuarioId, projetoId, cancellationToken);

    public async Task<List<Guid>> ListarProjetoIdsDoUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _repository.ListarProjetoIdsDoUsuarioAsync(usuarioId, cancellationToken);

    public async Task<Guid?> ObterResponsavelIdAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(ticketId, cancellationToken);
        return ticket.UsuarioResponsavel;
    }

    //==================================== FUNCOES ====================================
    public async Task MudarEstadoTicketAsync(int ticketId, int statusTicketId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarOuFalharAsync(ticketId, cancellationToken);

        _validacoes.ValidarStatusTicket(statusTicketId);

        if (statusTicketId == StatusTransferenciaId)
            throw new DomainException("Use o pedido de transferência para mover o ticket para essa etapa");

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

        // Sair da coluna Transferência equivale a cancelar o pedido
        if (ticket.StatusTicketId == StatusTransferenciaId)
            LimparTransferencia(ticket);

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

    //======================= TRANSFERENCIA (PEDIDO/APROVACAO) =======================

    public async Task SolicitarTransferenciaAsync(
        int ticketId, SolicitarTransferenciaDto dto, CancellationToken cancellationToken = default)
    {
        if (dto is null)
            throw new DomainException("Informe os dados da transferência.");

        if (!dto.UsuarioDestinoId.HasValue || dto.UsuarioDestinoId.Value == Guid.Empty)
            throw new DomainException("Informe o usuário de destino");

        var destinoId = dto.UsuarioDestinoId.Value;
        var ticket = await BuscarAtivoOuFalharAsync(ticketId, cancellationToken);

        if (ticket.StatusTicketId == StatusTransferenciaId)
            throw new DomainException("Este ticket já tem uma transferência pendente");

        var statusAtual = await _repository.PegarNomeStatusTicketAsync(ticket.StatusTicketId, cancellationToken);
        if (GameficacaoService.EhStatusConcluido(statusAtual))
            throw new DomainException("Não é possível transferir um ticket concluído");

        _validacoes.ValidarUsuario(destinoId);
        if (!await _repository.UsuarioParticipaDoProjetoAsync(destinoId, ticket.ProjetoId, cancellationToken))
            throw new DomainException("Usuário de destino não participa do projeto");

        if (ticket.UsuarioResponsavel == destinoId)
            throw new DomainException("O usuário de destino já é o responsável");

        var motivo = NormalizarMotivo(dto.Motivo);

        ticket.TransferenciaStatusAnteriorId = ticket.StatusTicketId;
        ticket.TransferenciaParaUsuarioId = destinoId;
        ticket.TransferenciaMotivo = motivo;
        ticket.TransferenciaSolicitadaEm = DateTime.UtcNow;
        ticket.StatusTicketId = StatusTransferenciaId;

        await _repository.AtualizarTicketAsync(ticket, cancellationToken);
    }

    public async Task AprovarTransferenciaAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarAtivoOuFalharAsync(ticketId, cancellationToken);
        var destinoId = ValidarTransferenciaPendente(ticket);

        _validacoes.ValidarUsuario(destinoId);
        if (!await _repository.UsuarioParticipaDoProjetoAsync(destinoId, ticket.ProjetoId, cancellationToken))
            throw new DomainException("Usuário de destino não participa do projeto");

        ticket.UsuarioResponsavel = destinoId;
        ticket.StatusTicketId = ticket.TransferenciaStatusAnteriorId ?? StatusPendenteId;
        LimparTransferencia(ticket);

        await _repository.AtualizarTicketAsync(ticket, cancellationToken);
    }

    public async Task RecusarTransferenciaAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await BuscarAtivoOuFalharAsync(ticketId, cancellationToken);
        _ = ValidarTransferenciaPendente(ticket);

        ticket.StatusTicketId = ticket.TransferenciaStatusAnteriorId ?? StatusPendenteId;
        LimparTransferencia(ticket);

        await _repository.AtualizarTicketAsync(ticket, cancellationToken);
    }

    private static Guid ValidarTransferenciaPendente(Ticket ticket)
    {
        if (ticket.StatusTicketId != StatusTransferenciaId ||
            !ticket.TransferenciaParaUsuarioId.HasValue ||
            !ticket.TransferenciaStatusAnteriorId.HasValue)
        {
            throw new DomainException("Este ticket não tem transferência pendente");
        }

        return ticket.TransferenciaParaUsuarioId.Value;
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
        ValidarFiltroListagem(filtro);

        var tickets = await _repository.ListarTicketsAsync(filtro, cancellationToken);

        return ParaDtos(tickets);
    }

    // Variante usada para Colaborador: só tickets dos projetos em que ele participa
    public async Task<List<ListarTicketDto>> ListarTicketsAsync(
        FiltroTicketDto filtro,
        IReadOnlyCollection<Guid> projetosPermitidos,
        CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroTicketDto();
        ValidarFiltroListagem(filtro);

        var tickets = await _repository.ListarTicketsAsync(filtro, projetosPermitidos, cancellationToken);

        return ParaDtos(tickets);
    }

    private void ValidarFiltroListagem(FiltroTicketDto filtro)
    {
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