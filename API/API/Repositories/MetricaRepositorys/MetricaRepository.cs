using API.Contexts;
using API.Domains;
using API.DTOs.MetricaDto;
using API.Interfaces.MetricaInterfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace API.Repositories.MetricaRepositorys
{
    public class MetricaRepository : IMetricaRepository
    {
        private readonly SkaL4bleContext _context;

        public MetricaRepository(SkaL4bleContext context)
        {
            _context = context;
        }

        public async Task<bool> UsuarioExisteAsync(
            Guid usuarioId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Usuario
                .AsNoTracking()
                .AnyAsync(
                    x => x.UsuarioId == usuarioId && x.Ativo,
                    cancellationToken);
        }
        // Include de tudo, para escrita (tracking)
        private IQueryable<FuncionarioMetrica> ComDetalhes() =>
            _context.FuncionarioMetrica
                .Include(x => x.MetricaVelocidade)
                .Include(x => x.MetricaQuantidade)
                .Include(x => x.MetricaQualidade);

        public async Task<FuncionarioMetrica?> ObterAtualAsync(
            Guid usuarioId, CancellationToken cancellationToken = default) =>
            await ComDetalhes().FirstOrDefaultAsync(x => x.UsuarioId == usuarioId, cancellationToken);

        public async Task<List<FuncionarioMetrica>> ListarAtuaisPorPeriodoAsync(
            DateTime periodoInicio, DateTime periodoFim, CancellationToken cancellationToken = default) =>
            await ComDetalhes()
                .Where(x => x.PeriodoInicio == periodoInicio && x.PeriodoFim == periodoFim)
                .ToListAsync(cancellationToken);

        public async Task<List<FuncionarioMetrica>> ListarAtuaisAsync(
    Guid usuarioId, FiltroMetricaDto filtro, CancellationToken cancellationToken = default)
        {
            IQueryable<FuncionarioMetrica> query = _context.FuncionarioMetrica
                .AsNoTracking()
                .Where(x => x.UsuarioId == usuarioId);

            if (filtro.IncluirVelocidade.HasValue)
                query = query.Include(x => x.MetricaVelocidade);

            if (filtro.IncluirQuantidade.HasValue)
                query = query.Include(x => x.MetricaQuantidade);

            if (filtro.IncluirQualidade.HasValue)
                query = query.Include(x => x.MetricaQualidade);

            if (filtro.PeriodoFinal != null)
            {
                var fim = filtro.PeriodoFinal.Date.AddDays(1); // inclui o dia inteiro
                query = query.Where(x => x.PeriodoInicio < fim);
            }

            if (filtro.PeriodoInicial != null)
            {
                var inicio = filtro.PeriodoInicial.Date;
                query = query.Where(x => x.PeriodoFim >= inicio);
            }

            return await query
                .OrderByDescending(x => x.PeriodoInicio)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Log_FuncionarioMetrica>> ListarHistoricoAsync(
    Guid usuarioId, FiltroMetricaDto filtro, CancellationToken cancellationToken = default)
        {
            IQueryable<Log_FuncionarioMetrica> query = _context.Log_FuncionarioMetrica
                .AsNoTracking()
                .Where(x => x.UsuarioId == usuarioId);

            if (filtro.IncluirVelocidade.HasValue)
                query = query.Include(x => x.Log_MetricaVelocidade);

            if (filtro.IncluirQuantidade.HasValue)
                query = query.Include(x => x.Log_MetricaQuantidade);

            if (filtro.IncluirQualidade.HasValue)
                query = query.Include(x => x.Log_MetricaQualidade);

            // Sobreposição de períodos
            if (filtro.PeriodoFinal != null)
            {
                var fim = filtro.PeriodoFinal.Date.AddDays(1);
                query = query.Where(x => x.PeriodoInicio < fim);
            }

            if (filtro.PeriodoInicial != null)
            {
                var inicio = filtro.PeriodoInicial.Date;
                query = query.Where(x => x.PeriodoFim >= inicio);
            }

            return await query
                .OrderByDescending(x => x.PeriodoInicio)
                .ThenByDescending(x => x.DataFechamento)
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> HistoricoExisteAsync(
            Guid usuarioId,
            DateTime periodoInicio,
            DateTime periodoFim,
            CancellationToken cancellationToken = default)
        {
            return await _context.Log_FuncionarioMetrica
                .AnyAsync(
                    x =>
                        x.UsuarioId == usuarioId &&
                        x.PeriodoInicio == periodoInicio &&
                        x.PeriodoFim == periodoFim,
                    cancellationToken);
        }

        public async Task<List<Ticket>>
            ListarTicketsDoPeriodoAsync(
                Guid usuarioId,
                DateTime periodoInicio,
                DateTime periodoFim,
                CancellationToken cancellationToken = default)
        {
            return await _context.Ticket
                .Include(x => x.StatusTicket)
                .Where(x =>
                    x.Ativo &&
                    x.UsuarioResponsavel == usuarioId &&
                    x.DataCriacao <= periodoFim &&
                    (
                        !x.DataEntrega.HasValue ||
                        x.DataEntrega.Value >= periodoInicio
                    ))
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public void AdicionarAtual(
            FuncionarioMetrica metrica)
        {
            _context.FuncionarioMetrica.Add(metrica);
        }

        public void AdicionarHistorico(
            Log_FuncionarioMetrica historico)
        {
            _context.Log_FuncionarioMetrica.Add(historico);
        }

        public async Task<int> SalvarAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(
                cancellationToken);
        }

        public async Task<IDbContextTransaction>
            IniciarTransacaoAsync(
                CancellationToken cancellationToken = default)
        {
            return await _context.Database.BeginTransactionAsync(
                cancellationToken);
        }
    }
}
