using API.Domains;
using API.DTOs.GameficacaoDto;
using API.Interfaces.GameficacaoInterfaces;

namespace API.Features.GameficacaoFeature;

public class CriarRecomendacaoTreinamento
{
    private readonly IGameficacaoRepository _repository;

    public CriarRecomendacaoTreinamento(
        IGameficacaoRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<RecomendacaoTipoTicketDto>> CriarRecomendacoesAsync(
        List<TipoTicketUsuario> tiposTicketUsuario,
        CancellationToken cancellationToken = default)
    {
        var demandas = await _repository.ListarDemandasPorTipoTicketAsync(cancellationToken);

        var tiposConhecidos =
            tiposTicketUsuario
                .ToDictionary(
                    x => x.TipoTicketId);

        var recomendacoes =
            new List<RecomendacaoTipoTicketDto>();

        foreach (var demanda in demandas)
        {
            tiposConhecidos.TryGetValue(
                demanda.TipoTicketId,
                out var tipoTicketUsuario);

            var nivelAtual = Math.Clamp(
                tipoTicketUsuario?.NivelTipoTicket ?? 1,
                1,
                10);

            var pontuacaoDemanda = demanda.PontuacaoDemanda;

            var trilhas =
                await _repository.ListarTrilhasPorTipoTicketAsync(
                    demanda.TipoTicketId,
                    cancellationToken);

            var trilhasDoNivelAtual =
                trilhas
                    .Where(x =>
                        x.Nivel == nivelAtual)
                    .ToList();

            if (trilhasDoNivelAtual.Count == 0)
                continue;

            recomendacoes.Add(
                CriarRecomendacao(
                    demanda,
                    nivelAtual,
                    pontuacaoDemanda,
                    trilhasDoNivelAtual));
        }

        return recomendacoes
            .OrderByDescending(
                x => x.PontuacaoDemanda)
            .ThenByDescending(
                x => x.QuantidadeTicketsRelacionados)
            .ThenBy(
                x => x.TipoTicketId)
            .Take(10)
            .ToList();
    }

    private static RecomendacaoTipoTicketDto CriarRecomendacao(
        DemandaTipoTicketDto demanda,
        int nivelAtual,
        decimal pontuacaoDemanda,
        List<TrilhaTreinamento> trilhas)
    {
        return new RecomendacaoTipoTicketDto
        {
            TipoTicketId =
                demanda.TipoTicketId,

            NomeTipoTicket =
                demanda.NomeTipoTicket,

            NivelAtual =
                nivelAtual,

            QuantidadeTicketsRelacionados =
                demanda.QuantidadeTickets,

            QuantidadeProjetosRelacionados =
                demanda.QuantidadeProjetos,

            PontuacaoDemanda =
                pontuacaoDemanda,

            Trilhas =
                trilhas
                    .Select(
                        x => new TrilhaRecomendadaDto
                        {
                            TrilhaTreinamentoId =
                                x.TrilhaTreinamentoId,

                            NomeTrilha =
                                x.NomeTrilha,

                            Descricao =
                                x.Descricao,

                            Nivel = x.Nivel
                        })
                    .ToList()
        };
    }
}
