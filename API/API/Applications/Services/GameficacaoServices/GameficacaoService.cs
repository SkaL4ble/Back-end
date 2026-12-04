using API.Applications.Conversoes.ConversoesDeDto.ConversoesGamificacaoDto;
using API.Domains;
using API.DTOs.GameficacaoDto;
using API.Features.GameficacaoFeature;
using API.Interfaces.GameficacaoInterfaces;
using API.Exceptions;

namespace API.Applications.Services.GameficacaoServices;

public class GameficacaoService
{
    private readonly IGameficacaoRepository _repository;
    private readonly CriarRecomendacaoTreinamento _recomendacao;

    public GameficacaoService(
        IGameficacaoRepository repository,
        CriarRecomendacaoTreinamento recomendacao)
    {
        _repository = repository;
        _recomendacao = recomendacao;
    }

    public async Task<ListarGameficacaoDto> ListarPorFuncionarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        await ValidarUsuarioAsync(usuarioId, cancellationToken);
        var gameficacao = await ObterOuCriarGameficacaoAsync(usuarioId, cancellationToken);
        var tiposTicket = await GarantirTiposTicketAsync(usuarioId, cancellationToken);
        await RecalcularGeralAsync(usuarioId, cancellationToken);
        await _repository.SalvarAsync(cancellationToken);

        gameficacao = (await _repository.ObterPorUsuarioIdAsync(usuarioId, cancellationToken))!;
        tiposTicket = await _repository.ListarTiposTicketPorUsuarioIdAsync(usuarioId, cancellationToken);
        var recomendacoes = await _recomendacao.CriarRecomendacoesAsync(tiposTicket, cancellationToken);

        return ConversaoGameficacao.ConverterParaDto(gameficacao, tiposTicket, recomendacoes);
    }

    public async Task InicializarParaUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        await ValidarUsuarioAsync(usuarioId, cancellationToken);
        await ObterOuCriarGameficacaoAsync(usuarioId, cancellationToken);
        await GarantirTiposTicketAsync(usuarioId, cancellationToken);
        await RecalcularGeralAsync(usuarioId, cancellationToken);
        await _repository.SalvarAsync(cancellationToken);
    }

    /// <summary>
    /// Concede experiência uma única vez e grava no próprio ticket o lançamento aplicado.
    /// </summary>
    public async Task RegistrarTicketConcluidoAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (ticket.GamificacaoAplicada || !ticket.UsuarioResponsavel.HasValue)
            return;

        var experiencia = CalcularNivelGameficacao.CalcularExperienciaPorPrioridade(ticket.Prioridade);
        var pontuacao = CalcularPontuacao(ticket);
        var tipo = await ObterOuCriarTipoTicketAsync(ticket.UsuarioResponsavel.Value, ticket.TipoTicketId, cancellationToken);

        tipo.ExperienciaTipoTicket = checked(tipo.ExperienciaTipoTicket + experiencia);
        tipo.NumeroAtribuicoes++;
        tipo.ValorAtribuicoes += pontuacao;
        AtualizarTipo(tipo);
        await RecalcularGeralAsync(ticket.UsuarioResponsavel.Value, cancellationToken);

        ticket.ExperienciaGamificacao = experiencia;
        ticket.PontuacaoGamificacao = pontuacao;
        ticket.GamificacaoAplicada = true;
        await _repository.SalvarAsync(cancellationToken);
    }

    /// <summary>
    /// Reverte exatamente o XP e a pontuação armazenados no ticket.
    /// </summary>
    public async Task ReverterTicketConcluidoAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (!ticket.GamificacaoAplicada || !ticket.UsuarioResponsavel.HasValue)
            return;

        var tipo = await ObterOuCriarTipoTicketAsync(ticket.UsuarioResponsavel.Value, ticket.TipoTicketId, cancellationToken);
        tipo.ExperienciaTipoTicket = Math.Max(0, tipo.ExperienciaTipoTicket - ticket.ExperienciaGamificacao);
        tipo.NumeroAtribuicoes = Math.Max(0, tipo.NumeroAtribuicoes - 1);
        tipo.ValorAtribuicoes = Math.Max(0, tipo.ValorAtribuicoes - ticket.PontuacaoGamificacao);
        AtualizarTipo(tipo);
        await RecalcularGeralAsync(ticket.UsuarioResponsavel.Value, cancellationToken);

        ticket.ExperienciaGamificacao = 0;
        ticket.PontuacaoGamificacao = 0;
        ticket.GamificacaoAplicada = false;
        await _repository.SalvarAsync(cancellationToken);
    }

    public static bool EhStatusConcluido(string? nomeStatus) =>
        nomeStatus is not null &&
        (nomeStatus.Equals("Concluido", StringComparison.OrdinalIgnoreCase) ||
         nomeStatus.Equals("Concluído", StringComparison.OrdinalIgnoreCase) ||
         nomeStatus.Equals("Finalizado", StringComparison.OrdinalIgnoreCase) ||
         nomeStatus.Equals("Fechado", StringComparison.OrdinalIgnoreCase));

    private async Task<UsuarioGameficacao> ObterOuCriarGameficacaoAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var gameficacao = await _repository.ObterPorUsuarioIdAsync(usuarioId, cancellationToken);
        if (gameficacao is not null)
        {
            if (gameficacao.Nivel < CalcularNivelGameficacao.NivelMinimo)
                gameficacao.Nivel = CalcularNivelGameficacao.NivelMinimo;
            return gameficacao;
        }

        gameficacao = new UsuarioGameficacao
        {
            UsuarioId = usuarioId,
            ExperienciaTotal = 0,
            Nivel = CalcularNivelGameficacao.NivelMinimo,
            DataAtualizacao = DateTime.UtcNow
        };

        _repository.AdicionarGameficacao(gameficacao);
        await _repository.SalvarAsync(cancellationToken);
        return gameficacao;
    }

    private async Task ValidarUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken)
    {
        if (usuarioId == Guid.Empty || !await _repository.UsuarioExisteAsync(usuarioId, cancellationToken))
            throw new DomainException("Usuário não encontrado ou inativo.");
    }

    private async Task<List<TipoTicketUsuario>> GarantirTiposTicketAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var existentes = await _repository.ListarTiposTicketPorUsuarioIdAsync(usuarioId, cancellationToken);
        var existentesIds = existentes.Select(x => x.TipoTicketId).ToHashSet();
        var adicionouAlgo = false;

        foreach (var tipo in await _repository.ListarTiposTicketAsync(cancellationToken))
        {
            if (existentesIds.Contains(tipo.TipoTicketId))
                continue;

            _repository.AdicionarTipoTicketUsuario(new TipoTicketUsuario
            {
                UsuarioId = usuarioId,
                TipoTicketId = tipo.TipoTicketId,
                NivelTipoTicket = CalcularNivelGameficacao.NivelMinimo,
                ExperienciaTipoTicket = 0,
                AfinidadeMedia = 0,
                NumeroAtribuicoes = 0,
                ValorAtribuicoes = 0,
                DataAtualizacao = DateTime.UtcNow
            });
            adicionouAlgo = true;
        }

        if (adicionouAlgo)
            await _repository.SalvarAsync(cancellationToken);

        return await _repository.ListarTiposTicketPorUsuarioIdAsync(usuarioId, cancellationToken);
    }

    private async Task<TipoTicketUsuario> ObterOuCriarTipoTicketAsync(Guid usuarioId, int tipoTicketId, CancellationToken cancellationToken = default)
    {
        var tipo = await _repository.ObterTipoTicketDoUsuarioAsync(usuarioId, tipoTicketId, cancellationToken);
        if (tipo is not null)
            return tipo;

        await GarantirTiposTicketAsync(usuarioId, cancellationToken);
        return await _repository.ObterTipoTicketDoUsuarioAsync(usuarioId, tipoTicketId, cancellationToken)
            ?? throw new DomainException("Tipo de ticket não encontrado para o funcionário.");
    }

    private void AtualizarTipo(TipoTicketUsuario tipo)
    {
        tipo.NivelTipoTicket = CalcularNivelGameficacao.CalcularNivel(tipo.ExperienciaTipoTicket);
        tipo.AfinidadeMedia = tipo.NumeroAtribuicoes == 0
            ? 0
            : Math.Round(tipo.ValorAtribuicoes / tipo.NumeroAtribuicoes, 2, MidpointRounding.AwayFromZero);
        tipo.DataAtualizacao = DateTime.UtcNow;
        _repository.AtualizarTipoTicketUsuario(tipo);
    }

    private async Task RecalcularGeralAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var gameficacao = await ObterOuCriarGameficacaoAsync(usuarioId, cancellationToken);
        var tipos = await _repository.ListarTiposTicketPorUsuarioIdAsync(usuarioId, cancellationToken);
        gameficacao.ExperienciaTotal = checked(tipos.Sum(x => x.ExperienciaTipoTicket));
        gameficacao.Nivel = CalcularNivelGameficacao.CalcularNivel(gameficacao.ExperienciaTotal);
        gameficacao.DataAtualizacao = DateTime.UtcNow;
        _repository.AtualizarGameficacao(gameficacao);
    }

    private static decimal CalcularPontuacao(Ticket ticket)
    {
        decimal pontuacao = ticket.Prioridade switch
        {
            1 => 100,
            2 => 75,
            3 => 50,
            _ => 0
        };

        if (ticket.DataPrazo.HasValue && ticket.DataEntrega.HasValue)
            pontuacao += ticket.DataEntrega.Value <= ticket.DataPrazo.Value ? 10 : -10;

        return CalcularNivelGameficacao.LimitarNota(pontuacao);
    }
}