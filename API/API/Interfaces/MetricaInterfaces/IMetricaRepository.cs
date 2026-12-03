using API.Domains;
using API.DTOs.MetricaDto;
using Microsoft.EntityFrameworkCore.Storage;

namespace API.Interfaces.MetricaInterfaces;

public interface IMetricaRepository
{
    // Validação e existência
    Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<bool> HistoricoExisteAsync(Guid usuarioId, DateTime periodoInicio, DateTime periodoFim, CancellationToken cancellationToken = default);

    // Métricas (com rastreamento, carregam as 3 sub-métricas, usadas para escrita)
    Task<FuncionarioMetrica?> ObterAtualAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<List<FuncionarioMetrica>> ListarAtuaisPorPeriodoAsync(DateTime periodoInicio, DateTime periodoFim, CancellationToken cancellationToken = default);

    // Métricas (somente leitura, Include condicional via filtro)
    Task<List<FuncionarioMetrica>> ListarAtuaisAsync(Guid usuarioId, FiltroMetricaDto filtro, CancellationToken cancellationToken = default);

    // Histórico e tickets
    Task<List<Log_FuncionarioMetrica>> ListarHistoricoAsync(Guid usuarioId, FiltroMetricaDto filtro, CancellationToken cancellationToken = default);
    Task<List<Ticket>> ListarTicketsDoPeriodoAsync(Guid usuarioId, DateTime periodoInicio, DateTime periodoFim, CancellationToken cancellationToken = default);

    // Persistência e transação
    void AdicionarAtual(FuncionarioMetrica metrica);
    void AdicionarHistorico(Log_FuncionarioMetrica historico);
    Task<int> SalvarAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> IniciarTransacaoAsync(CancellationToken cancellationToken = default);
}