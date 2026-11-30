using API.Applications.Conversoes.ConversoesDeDto;
using API.Contexts;
using API.Domains;
using API.DTOs.ListarMetricaDto;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace API.Repositories
{
    public class MetricaRepository : IMetricaRepository
    {
        private readonly SkaL4bleContext _context;

        public MetricaRepository(SkaL4bleContext context)
        {
            _context = context;
        }

        public async Task<FuncionarioMetrica?> ObterAtualAsync
            (Guid usuarioId, CancellationToken cancellationToken = default)
        {
                return await _context.FuncionarioMetrica
                .FirstOrDefaultAsync(
                    x => x.UsuarioId == usuarioId,
                    cancellationToken);
        }

        public async Task<List<ListarMetricaDto>> ObterHistoricoDoFuncionarioAsync(
            Guid usuarioId,
            DateTime periodoInicio,
            DateTime periodoFim,
            CancellationToken cancellationToken = default)
        {
            var metrica = await _context.Log_FuncionarioMetrica.Where(x =>
                x.PeriodoInicio > periodoInicio &&
                x.PeriodoFim < periodoFim &&
                x.UsuarioId == usuarioId)
                .OrderBy(x => x.PeriodoInicio)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return metrica.Select(x => ConversaoMetrica.ConverterHistoricoParaDto(x)).ToList();
        }

        public async Task<List<FuncionarioMetrica>>ListarAtuaisPorPeriodoAsync(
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
