using API.Applications.Auxiliares;
using API.Applications.Conversoes.ConversoesDeDto;
using API.Domains;
using API.DTOs.GameficacaoDto;
using API.Interfaces;

namespace API.Applications.Services;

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

    public ListarGameficacaoDto ListarPorFuncionario(Guid usuarioId)
    {
        var gameficacao = ObterOuCriarGameficacao(usuarioId);
        var tiposTicket = GarantirTiposTicket(usuarioId);
        RecalcularGeral(usuarioId);
        _repository.Salvar();

        gameficacao = _repository.ObterPorUsuarioId(usuarioId)!;
        tiposTicket = _repository.ListarTiposTicketPorUsuarioId(usuarioId);
        var recomendacoes = _recomendacao.CriarRecomendacoes(tiposTicket);

        return ConversaoGameficacao.ConverterParaDto(gameficacao, tiposTicket, recomendacoes);
    }

    public void InicializarParaUsuario(Guid usuarioId)
    {
        ObterOuCriarGameficacao(usuarioId);
        GarantirTiposTicket(usuarioId);
        RecalcularGeral(usuarioId);
        _repository.Salvar();
    }

    /// <summary>
    /// Concede experiência uma única vez e grava no próprio ticket o lançamento aplicado.
    /// </summary>
    public Task RegistrarTicketConcluidoAsync(Ticket ticket)
    {
        if (ticket.GamificacaoAplicada || !ticket.UsuarioResponsavel.HasValue)
            return Task.CompletedTask;

        var experiencia = CalcularNivelGameficacao.CalcularExperienciaPorPrioridade(ticket.Prioridade);
        var pontuacao = CalcularPontuacao(ticket);
        var tipo = ObterOuCriarTipoTicket(ticket.UsuarioResponsavel.Value, ticket.TipoTicketId);

        tipo.ExperienciaTipoTicket = checked(tipo.ExperienciaTipoTicket + experiencia);
        tipo.NumeroAtribuicoes++;
        tipo.ValorAtribuicoes += pontuacao;
        AtualizarTipo(tipo);
        RecalcularGeral(ticket.UsuarioResponsavel.Value);

        ticket.ExperienciaGamificacao = experiencia;
        ticket.PontuacaoGamificacao = pontuacao;
        ticket.GamificacaoAplicada = true;
        _repository.Salvar();

        return Task.CompletedTask;
    }

    /// <summary>
    /// Reverte exatamente o XP e a pontuação armazenados no ticket.
    /// </summary>
    public Task ReverterTicketConcluidoAsync(Ticket ticket)
    {
        if (!ticket.GamificacaoAplicada || !ticket.UsuarioResponsavel.HasValue)
            return Task.CompletedTask;

        var tipo = ObterOuCriarTipoTicket(ticket.UsuarioResponsavel.Value, ticket.TipoTicketId);
        tipo.ExperienciaTipoTicket = Math.Max(0, tipo.ExperienciaTipoTicket - ticket.ExperienciaGamificacao);
        tipo.NumeroAtribuicoes = Math.Max(0, tipo.NumeroAtribuicoes - 1);
        tipo.ValorAtribuicoes = Math.Max(0, tipo.ValorAtribuicoes - ticket.PontuacaoGamificacao);
        AtualizarTipo(tipo);
        RecalcularGeral(ticket.UsuarioResponsavel.Value);

        ticket.ExperienciaGamificacao = 0;
        ticket.PontuacaoGamificacao = 0;
        ticket.GamificacaoAplicada = false;
        _repository.Salvar();

        return Task.CompletedTask;
    }

    public static bool EhStatusConcluido(string? nomeStatus) =>
        nomeStatus is not null &&
        (nomeStatus.Equals("Concluido", StringComparison.OrdinalIgnoreCase) ||
         nomeStatus.Equals("Concluído", StringComparison.OrdinalIgnoreCase) ||
         nomeStatus.Equals("Finalizado", StringComparison.OrdinalIgnoreCase) ||
         nomeStatus.Equals("Fechado", StringComparison.OrdinalIgnoreCase));

    private UsuarioGameficacao ObterOuCriarGameficacao(Guid usuarioId)
    {
        var gameficacao = _repository.ObterPorUsuarioId(usuarioId);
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
        _repository.Salvar();
        return gameficacao;
    }

    private List<TipoTicketUsuario> GarantirTiposTicket(Guid usuarioId)
    {
        var existentes = _repository.ListarTiposTicketPorUsuarioId(usuarioId);
        var existentesIds = existentes.Select(x => x.TipoTicketId).ToHashSet();

        foreach (var tipo in _repository.ListarTiposTicket())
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
                DataAtualizacao = DateTime.UtcNow,
                TipoTicket = tipo
            });
        }

        _repository.Salvar();
        return _repository.ListarTiposTicketPorUsuarioId(usuarioId);
    }

    private TipoTicketUsuario ObterOuCriarTipoTicket(Guid usuarioId, int tipoTicketId)
    {
        var tipo = _repository.ObterTipoTicketDoUsuario(usuarioId, tipoTicketId);
        if (tipo is not null)
            return tipo;

        GarantirTiposTicket(usuarioId);
        return _repository.ObterTipoTicketDoUsuario(usuarioId, tipoTicketId)
            ?? throw new InvalidOperationException("Tipo de ticket não encontrado para o funcionário.");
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

    private void RecalcularGeral(Guid usuarioId)
    {
        var gameficacao = ObterOuCriarGameficacao(usuarioId);
        var tipos = _repository.ListarTiposTicketPorUsuarioId(usuarioId);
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
