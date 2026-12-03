using API.Contexts;
using API.Domains;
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

        public async Task<FuncionarioMetrica?> ObterAtualAsync
            (Guid usuarioId, CancellationToken cancellationToken = default)
        {
            return await _context.FuncionarioMetrica
                .FirstOrDefaultAsync(
                    x => x.UsuarioId == usuarioId,
                    cancellationToken);
        }

        public async Task<List<Log_FuncionarioMetrica>> ListarHistoricoAsync(
            Guid usuarioId,
            DateTime? periodoInicio = null,
            DateTime? periodoFim = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<Log_FuncionarioMetrica> query = _context
                .Log_FuncionarioMetrica
                .AsNoTracking()
                .Where(x => x.UsuarioId == usuarioId);

            if (periodoInicio.HasValue)
            {
                query = query.Where(x => x.PeriodoInicio >= periodoInicio.Value);
            }

            if (periodoFim.HasValue)
            {
                query = query.Where(x => x.PeriodoFim <= periodoFim.Value);
            }

            return await query
                .OrderByDescending(x => x.PeriodoInicio)
                .ThenByDescending(x => x.DataFechamento)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<FuncionarioMetrica>>
            ListarAtuaisPorPeriodoAsync(
                DateTime periodoInicio,
                DateTime periodoFim,
                CancellationToken cancellationToken = default)
        {
            return await _context.FuncionarioMetrica.Where(x =>
                    x.PeriodoInicio == periodoInicio &&
                    x.PeriodoFim == periodoFim)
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
