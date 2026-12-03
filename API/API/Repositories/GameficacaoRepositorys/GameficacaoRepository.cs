using API.Contexts;
using API.Domains;
using API.DTOs.GameficacaoDto;
using API.Interfaces.GameficacaoInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.GameficacaoRepositorys;

public class GameficacaoRepository : IGameficacaoRepository
{
    private readonly SkaL4bleContext _context;

    public GameficacaoRepository(SkaL4bleContext context)
    {
        _context = context;
    }

    public async Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _context.Usuario.AnyAsync(x => x.UsuarioId == usuarioId && x.Ativo, cancellationToken);

    public async Task<UsuarioGameficacao?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _context.UsuarioGameficacao.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId, cancellationToken);

    public async Task<List<TipoTicket>> ListarTiposTicketAsync(CancellationToken cancellationToken = default) =>
        await _context.TipoTicket
            .AsNoTracking()
            .OrderBy(x => x.TipoTicketId)
            .ToListAsync(cancellationToken);

    public async Task<List<TipoTicketUsuario>> ListarTiposTicketPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _context.TipoTicketUsuario
            .Include(x => x.TipoTicket)
            .Where(x => x.UsuarioId == usuarioId)
            .OrderByDescending(x => x.NivelTipoTicket)
            .ThenByDescending(x => x.AfinidadeMedia)
            .ToListAsync(cancellationToken);

    public async Task<TipoTicketUsuario?> ObterTipoTicketDoUsuarioAsync(Guid usuarioId, int tipoTicketId, CancellationToken cancellationToken = default) =>
        await _context.TipoTicketUsuario
            .Include(x => x.TipoTicket)
            .FirstOrDefaultAsync(x => x.UsuarioId == usuarioId && x.TipoTicketId == tipoTicketId, cancellationToken);

    public async Task<List<DemandaTipoTicketDto>> ListarDemandasPorTipoTicketAsync(CancellationToken cancellationToken = default) =>
        await _context.Ticket
            .AsNoTracking()
            .Include(x => x.TipoTicket)
            .Where(x => x.Ativo && x.TipoTicket.NomeTipoTicket != "Fullstack")
            .GroupBy(x => new { x.TipoTicketId, x.TipoTicket.NomeTipoTicket })
            .Select(grupo => new DemandaTipoTicketDto
            {
                TipoTicketId = grupo.Key.TipoTicketId,
                NomeTipoTicket = grupo.Key.NomeTipoTicket,
                QuantidadeTickets = grupo.Count(),
                PontuacaoDemanda = grupo.Sum(x =>
                    x.Prioridade == 1 ? 3 :
                    x.Prioridade == 2 ? 2 :
                    x.Prioridade == 3 ? 1 : 0),
                QuantidadeProjetos = grupo.Select(x => x.ProjetoId).Distinct().Count()
            })
            .OrderByDescending(x => x.PontuacaoDemanda)
            .ThenByDescending(x => x.QuantidadeTickets)
            .ToListAsync(cancellationToken);

    public async Task<List<TrilhaTreinamento>> ListarTrilhasPorTipoTicketAsync(int tipoTicketId, CancellationToken cancellationToken = default) =>
        await _context.TrilhaTreinamento
            .Include(x => x.TrilhaTreinamentoTipoTicket)
            .Where(x => x.Ativa && x.TrilhaTreinamentoTipoTicket.Any(y => y.TipoTicketId == tipoTicketId))
            .OrderBy(x => x.Nivel)
            .ToListAsync(cancellationToken);

    public void AdicionarGameficacao(UsuarioGameficacao gameficacao) =>
        _context.UsuarioGameficacao.Add(gameficacao);

    public void AdicionarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario) =>
        _context.TipoTicketUsuario.Add(tipoTicketUsuario);

    public void AtualizarGameficacao(UsuarioGameficacao gameficacao) =>
        _context.UsuarioGameficacao.Update(gameficacao);

    public void AtualizarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario) =>
        _context.TipoTicketUsuario.Update(tipoTicketUsuario);

    public async Task<int> SalvarAsync(CancellationToken cancellationToken = default) =>
        await _context.SaveChangesAsync(cancellationToken);
}
