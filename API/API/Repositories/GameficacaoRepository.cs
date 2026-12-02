using API.Contexts;
using API.Domains;
using API.DTOs.GameficacaoDto;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories;

public class GameficacaoRepository : IGameficacaoRepository
{
    private readonly SkaL4bleContext _context;

    public GameficacaoRepository(SkaL4bleContext context)
    {
        _context = context;
    }

    public UsuarioGameficacao? ObterPorUsuarioId(Guid usuarioId) =>
        _context.UsuarioGameficacao.FirstOrDefault(x => x.UsuarioId == usuarioId);

    public List<TipoTicket> ListarTiposTicket() =>
        _context.TipoTicket
            .AsNoTracking()
            .OrderBy(x => x.TipoTicketId)
            .ToList();

    public List<TipoTicketUsuario> ListarTiposTicketPorUsuarioId(Guid usuarioId) =>
        _context.TipoTicketUsuario
            .Include(x => x.TipoTicket)
            .Where(x => x.UsuarioId == usuarioId)
            .OrderByDescending(x => x.NivelTipoTicket)
            .ThenByDescending(x => x.AfinidadeMedia)
            .ToList();

    public TipoTicketUsuario? ObterTipoTicketDoUsuario(Guid usuarioId, int tipoTicketId) =>
        _context.TipoTicketUsuario
            .Include(x => x.TipoTicket)
            .FirstOrDefault(x => x.UsuarioId == usuarioId && x.TipoTicketId == tipoTicketId);

    public List<DemandaTipoTicketDto> ListarDemandasPorTipoTicket() =>
        _context.Ticket
            .AsNoTracking()
            .Include(x => x.TipoTicket)
            .Where(x => x.Ativo)
            .GroupBy(x => new { x.TipoTicketId, x.TipoTicket.NomeTipoTicket })
            .Select(grupo => new DemandaTipoTicketDto
            {
                TipoTicketId = grupo.Key.TipoTicketId,
                NomeTipoTicket = grupo.Key.NomeTipoTicket,
                QuantidadeTickets = grupo.Count(),
                QuantidadeProjetos = grupo.Select(x => x.ProjetoId).Distinct().Count()
            })
            .OrderByDescending(x => x.QuantidadeTickets)
            .ToList();

    public List<TrilhaTreinamento> ListarTrilhasPorTipoTicket(int tipoTicketId) =>
        _context.TrilhaTreinamento
            .Include(x => x.TrilhaTreinamentoTipoTicket)
            .Where(x => x.Ativa && x.TrilhaTreinamentoTipoTicket.Any(y => y.TipoTicketId == tipoTicketId))
            .OrderBy(x => x.NivelInicial)
            .ToList();

    public void AdicionarGameficacao(UsuarioGameficacao gameficacao) =>
        _context.UsuarioGameficacao.Add(gameficacao);

    public void AdicionarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario) =>
        _context.TipoTicketUsuario.Add(tipoTicketUsuario);

    public void AtualizarGameficacao(UsuarioGameficacao gameficacao) =>
        _context.UsuarioGameficacao.Update(gameficacao);

    public void AtualizarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario) =>
        _context.TipoTicketUsuario.Update(tipoTicketUsuario);

    public void Salvar() => _context.SaveChanges();
}
