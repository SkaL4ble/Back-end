using API.Applications.Conversoes.ConversoesDeDto.ConversoesMetricaDto;
using API.Applications.Services.GameficacaoServices;
using API.Domains;
using API.DTOs.ListarMetricaDto;
using API.DTOs.MetricaDto;
using API.DTOs.SonarQubeDto.ListagemDto;
using API.Exceptions;
using API.Features.MetricaFeature;
using API.Interfaces.MetricaInterfaces;

namespace API.Applications.Services.MetricasServices;

public class MetricasService
{
    private readonly IMetricaRepository _repository;
    private readonly GameficacaoService _serviceGameficacao;

    public MetricasService(IMetricaRepository repository, GameficacaoService serviceGameficacao)
    {
        _repository = repository;
        _serviceGameficacao = serviceGameficacao;
    }

    // ============================== REGISTRO DE EVENTOS ==============================

    public async Task RegistrarTicketAtribuidoAsync(
        Ticket ticket,
        CancellationToken cancellationToken = default)
    {
        if (!ticket.UsuarioResponsavel.HasValue)
            return;

        var metrica = await ObterOuCriarAtualAsync(
            ticket.UsuarioResponsavel.Value,
            ticket.DataCriacao,
            cancellationToken);

        metrica.MetricaQuantidade.TicketsAtribuidos++;
        metrica.DataAtualizacao = DateTime.UtcNow;

        await _repository.SalvarAsync(cancellationToken);
    }

    public async Task RegistrarTicketConcluidoAsync(
        Ticket ticket,
        CancellationToken cancellationToken = default)
    {
        if (!ticket.UsuarioResponsavel.HasValue)
            return;

        var dataEntrega = ticket.DataEntrega ?? DateTime.UtcNow;
        var metrica = await ObterOuCriarAtualAsync(
            ticket.UsuarioResponsavel.Value,
            dataEntrega,
            cancellationToken);

        var quantidade = metrica.MetricaQuantidade;

        quantidade.TicketsConcluidos++;
        quantidade.PontosQuantidade += MetricaCalculos.ObterPesoPrioridade(ticket.Prioridade);
        MetricaCalculos.RegistrarPrioridade(quantidade, ticket.Prioridade);

        if (ticket.DataPrazo.HasValue)
        {
            MetricaCalculos.RegistrarResultadoComPrazo(
                metrica.MetricaVelocidade,
                ticket.DataPrazo.Value,
                dataEntrega);
        }

        metrica.UltimaAtividade = dataEntrega;
        metrica.DataAtualizacao = DateTime.UtcNow;
        MetricaCalculos.RecalcularNotas(metrica);

        await _repository.SalvarAsync(cancellationToken);
    }

    public async Task AtualizarQualidadeSonarAsync(
        Guid usuarioId,
        MetricasAutorSonarDto metricasSonar,
        CancellationToken cancellationToken = default)
    {
        var agora = DateTime.UtcNow;
        var metrica = await ObterOuCriarAtualAsync(usuarioId, agora, cancellationToken);
        var q = metrica.MetricaQualidade;

        q.QualidadeSonar = MetricaCalculos.CalcularQualidade(metricasSonar);
        q.QualidadeManutencao = MetricaCalculos.LimitarNota(metricasSonar.NivelManutencao);
        q.QualidadeConfiabilidade = MetricaCalculos.LimitarNota(metricasSonar.NivelConfiabilidade);
        q.QualidadeSeguranca = MetricaCalculos.LimitarNota(metricasSonar.NivelSeguranca);
        q.IssuesManutencao = metricasSonar.IssuesManutencao;
        q.IssuesConfiabilidade = metricasSonar.IssuesConfiabilidade;
        q.IssuesSeguranca = metricasSonar.IssuesSeguranca;
        q.DataUltimaQualidadeSonar = agora;

        metrica.NotaQualidade = q.QualidadeSonar;
        metrica.DataAtualizacao = agora;

        await _repository.SalvarAsync(cancellationToken);
    }

    // ============================== FECHAMENTO DE PERIODO ==============================

    public async Task FecharTrimestreAsync(
        DateTime dataReferencia,
        CancellationToken cancellationToken = default)
    {
        var periodo = PeriodoMetrica.Criar(dataReferencia);
        var proximoPeriodo = periodo.Proximo;
        var metricas = await _repository.ListarAtuaisPorPeriodoAsync(
            periodo.Inicio,
            periodo.Fim,
            cancellationToken);

        await using var transacao = await _repository.IniciarTransacaoAsync(cancellationToken);

        try
        {
            var agora = DateTime.UtcNow;

            foreach (var metrica in metricas)
            {
                if (await _repository.HistoricoExisteAsync(
                    metrica.UsuarioId,
                    periodo.Inicio,
                    periodo.Fim,
                    cancellationToken))
                {
                    continue;
                }

                await AtualizarAtrasosAsync(metrica, periodo, agora, cancellationToken);

                var diasSemAtividade = MetricaCalculos.CalcularDiasSemAtividade(metrica, agora);

                metrica.NotaVelocidade = MetricaCalculos.LimitarNota(
                    metrica.NotaVelocidade - MetricaCalculos.CalcularPenalidadeInatividade(diasSemAtividade));
                metrica.MetricaVelocidade.DiasSemAtividade = diasSemAtividade;

                _repository.AdicionarHistorico(ConversaoMetrica.ConverterParaHistorico(metrica));
                MetricaCalculos.ResetarParaNovoPeriodo(metrica, proximoPeriodo);
            }

            await _repository.SalvarAsync(cancellationToken);
            await transacao.CommitAsync(cancellationToken);
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // ============================== CONSULTAS ==============================

    public async Task<List<ListarMetricaDto>> ListarMetricasAsync(
        Guid usuarioId,
        FiltroMetricaDto filtro,
        CancellationToken cancellationToken = default)
    {
        await ValidarUsuarioAsync(usuarioId, cancellationToken);

        if (filtro.PeriodoInicial != null &&
            filtro.PeriodoFinal != null &&
            filtro.PeriodoInicial > filtro.PeriodoFinal)
        {
            throw new DomainException(
                "O período inicial não pode ser maior que o período final.");
        }

        var metricas = await _repository.ListarAtuaisAsync(usuarioId, filtro, cancellationToken);

        return metricas
            .Select(ConversaoMetrica.ConverterParaDto)
            .ToList();
    }

    public async Task<List<ListarHistoricoMetricaDto>> ListarHistoricoAsync(
    Guid usuarioId,
    FiltroMetricaDto filtro,
    CancellationToken cancellationToken = default)
    {
        await ValidarUsuarioAsync(usuarioId, cancellationToken);

        if (filtro.PeriodoInicial != null &&
            filtro.PeriodoFinal != null &&
            filtro.PeriodoInicial > filtro.PeriodoFinal)
        {
            throw new DomainException(
                "O período inicial não pode ser maior que o período final.");
        }

        var historicos = await _repository.ListarHistoricoAsync(usuarioId, filtro, cancellationToken);

        return historicos
            .Select(ConversaoMetrica.ConverterHistoricoParaDto)
            .ToList();
    }

    // ============================== AUXILIARES PRIVADOS ==============================

    private async Task ValidarUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        if (usuarioId == Guid.Empty ||
            !await _repository.UsuarioExisteAsync(usuarioId, cancellationToken))
        {
            throw new KeyNotFoundException("Usuário não encontrado ou inativo.");
        }
    }

    private async Task<FuncionarioMetrica> ObterOuCriarAtualAsync(
        Guid usuarioId,
        DateTime dataReferencia,
        CancellationToken cancellationToken)
    {
        var existente = await _repository.ObterAtualAsync(usuarioId, cancellationToken);
        if (existente is not null)
            return existente;

        var novaMetrica = MetricaCalculos.CriarAtual(
            usuarioId,
            PeriodoMetrica.Criar(dataReferencia));

        _repository.AdicionarAtual(novaMetrica);
        return novaMetrica;
    }

    private async Task AtualizarAtrasosAsync(
        FuncionarioMetrica metrica,
        PeriodoMetrica periodo,
        DateTime agora,
        CancellationToken cancellationToken)
    {
        var tickets = await _repository.ListarTicketsDoPeriodoAsync(
            metrica.UsuarioId,
            periodo.Inicio,
            periodo.Fim,
            cancellationToken);

        var velocidade = metrica.MetricaVelocidade;
        velocidade.TicketsAbertosAtrasados = 0;
        var diasAtraso = 0;

        foreach (var ticket in tickets)
        {
            if (!ticket.DataPrazo.HasValue ||
                MetricaCalculos.EstaConcluido(ticket) ||
                agora <= ticket.DataPrazo.Value)
            {
                continue;
            }

            velocidade.TicketsAbertosAtrasados++;
            diasAtraso += MetricaCalculos.CalcularDiasAtraso(ticket.DataPrazo.Value, agora);
        }

        velocidade.DiasAtrasoAcumulados += diasAtraso;
        MetricaCalculos.RecalcularNotas(metrica);
    }
}