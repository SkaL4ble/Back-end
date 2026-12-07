using API.Contexts;
using API.Domains;
using API.DTOs.TicketDto;
using API.Interfaces.TicketInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.TicketRepositorys;

public class TicketRepository : ITicketRepository
{
    private readonly SkaL4bleContext _context;

    public TicketRepository(SkaL4bleContext context)
    {
        _context = context;
    }

    // ================================= CRUD =================================

    public async Task<Ticket?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _context.Ticket
            .Include(t => t.Projeto)
            .Include(t => t.TipoTicket)
            .Include(t => t.StatusTicket)
            .Include(t => t.UsuarioResponsavelNavigation)
            .Include(t => t.TransferenciaParaUsuarioNavigation)
            .Include(t => t.TicketUsuario)
                .ThenInclude(tu => tu.Usuario)
            .FirstOrDefaultAsync(t => t.TicketId == id, cancellationToken);

    public async Task AdicionarTicketAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        await _context.Ticket.AddAsync(ticket, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarTicketAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        _context.Ticket.Update(ticket);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeletarTicketAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        // Soft delete: preserva o histórico e os vínculos do ticket.
        ticket.Ativo = false;
        _context.Ticket.Update(ticket);
        await _context.SaveChangesAsync(cancellationToken);
    }

    // ================================ VALIDACOES ================================

    public async Task<Usuario?> ObterUsuarioPorIdAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _context.Usuario.FirstOrDefaultAsync(u => u.UsuarioId == usuarioId && u.Ativo, cancellationToken);

    public async Task<bool> ColaboradorExisteAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _context.TicketUsuario.AnyAsync(tu =>
            tu.TicketId == ticketId &&
            tu.UsuarioId == usuarioId, cancellationToken);

    public async Task<bool> UsuarioParticipaDoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default) =>
        await _context.Projeto.AnyAsync(p =>
            p.ProjetoId == projetoId &&
            p.Ativo &&
            p.Usuario.Any(u => u.UsuarioId == usuarioId && u.Ativo), cancellationToken);

    public async Task<bool> UsuarioParticipaDoTicketAsync(Guid usuarioId, int ticketId, CancellationToken cancellationToken = default)
    {
        return await _context.Ticket.AnyAsync(t =>
            t.TicketId == ticketId &&
            (t.UsuarioResponsavel == usuarioId || t.TicketUsuario.Any(u => u.UsuarioId == usuarioId)),
            cancellationToken);
    }

    public async Task<List<Guid>> ListarProjetoIdsDoUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _context.Projeto
            .Where(p => p.Ativo &&
                (p.Autor == usuarioId ||
                 p.Usuario.Any(u => u.UsuarioId == usuarioId && u.Ativo)))
            .Select(p => p.ProjetoId)
            .ToListAsync(cancellationToken);

    // ================================ CONSULTAS =================================

    private IQueryable<Ticket> TicketsAtivos() =>
        _context.Ticket
            .Where(t => t.Ativo)
            .Include(t => t.Projeto)
            .Include(t => t.TipoTicket)
            .Include(t => t.StatusTicket)
            .Include(t => t.UsuarioResponsavelNavigation)
            .Include(t => t.TransferenciaParaUsuarioNavigation)
            .Include(t => t.TicketUsuario)
            .ThenInclude(tu => tu.Usuario)
            .AsNoTracking();

    public async Task<List<Ticket>> ListarTicketsAsync(CancellationToken cancellationToken = default) =>
        await TicketsAtivos().ToListAsync(cancellationToken);

    public async Task<List<Ticket>> ListarTicketsAsync(FiltroTicketDto filtro, CancellationToken cancellationToken = default) =>
        await AplicarFiltro(TicketsAtivos(), filtro)
            .OrderByDescending(ticket => ticket.DataCriacao)
            .ToListAsync(cancellationToken);

    // Variante usada para Colaborador: restringe aos projetos em que ele participa
    public async Task<List<Ticket>> ListarTicketsAsync(
        FiltroTicketDto filtro,
        IReadOnlyCollection<Guid> projetosPermitidos,
        CancellationToken cancellationToken = default)
    {
        if (projetosPermitidos.Count == 0)
            return new List<Ticket>();

        var query = AplicarFiltro(TicketsAtivos(), filtro)
            .Where(ticket => projetosPermitidos.Contains(ticket.ProjetoId));

        return await query
            .OrderByDescending(ticket => ticket.DataCriacao)
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<Ticket> AplicarFiltro(IQueryable<Ticket> query, FiltroTicketDto filtro)
    {
        if (filtro.UsuarioId.HasValue)
        {
            var usuarioId = filtro.UsuarioId.Value;

            query = query.Where(ticket =>
                ticket.UsuarioResponsavel == usuarioId ||
                ticket.TicketUsuario.Any(tu => tu.UsuarioId == usuarioId));
        }

        if (filtro.ProjetoId.HasValue)
        {
            query = query.Where(ticket =>
                ticket.ProjetoId == filtro.ProjetoId.Value);
        }

        if (filtro.StatusTicketId.HasValue)
        {
            query = query.Where(ticket =>
                ticket.StatusTicketId == filtro.StatusTicketId.Value);
        }

        if (filtro.TipoTicketId.HasValue)
        {
            query = query.Where(ticket =>
                ticket.TipoTicketId == filtro.TipoTicketId.Value);
        }

        if (filtro.Prioridade.HasValue)
        {
            query = query.Where(ticket =>
                ticket.Prioridade == filtro.Prioridade.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Nome))
        {
            var nome = filtro.Nome.Trim();

            query = query.Where(ticket =>
                ticket.NomeTicket.Contains(nome));
        }

        if (filtro.DataInicio.HasValue)
        {
            query = query.Where(ticket =>
                ticket.DataCriacao >= filtro.DataInicio.Value);
        }

        if (filtro.DataFim.HasValue)
        {
            var dataFimExclusiva = filtro.DataFim.Value
                .Date
                .AddDays(1);

            query = query.Where(ticket =>
                ticket.DataCriacao < dataFimExclusiva);
        }

        return query;
    }

    public async Task<List<Usuario>> ListarColaboradoresAsync(int ticketId, CancellationToken cancellationToken = default) =>
        await _context.Usuario
            .Where(u => u.Ticket.Any(t => t.TicketId == ticketId) && u.Ativo)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<List<Ticket>> ListarTicketsPorPeriodoAsync(DateTime dataInicio, DateTime dataFim, CancellationToken cancellationToken = default) =>
        await TicketsAtivos()
            .Where(t => t.DataCriacao >= dataInicio && t.DataCriacao < dataFim.Date.AddDays(1))
            .ToListAsync(cancellationToken);

    public async Task<List<Ticket>> ListarTicketsForaDoPrazoAsync(FiltroTicketForaOuDentro filtro, CancellationToken cancellationToken = default)
    {
        var query = TicketsAtivos()
            .Where(t => t.DataPrazo.HasValue && t.DataEntrega.HasValue && ((t.DataEntrega.HasValue && t.DataEntrega.Value > t.DataPrazo.Value) ||
                 (!t.DataEntrega.HasValue && t.DataPrazo.Value < DateTime.UtcNow)));

        if (filtro.ProjetoId != Guid.Empty)
        {
            query = query.Where(t => t.ProjetoId == filtro.ProjetoId);
        }
        else if (filtro.UsuarioId != Guid.Empty)
        {
            query = query.Where(t => t.UsuarioResponsavel == filtro.UsuarioId || t.TicketUsuario.Any(u => u.UsuarioId == filtro.UsuarioId));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<List<Ticket>> ListarTicketsDentroDoPrazoAsync(FiltroTicketForaOuDentro filtro, CancellationToken cancellationToken = default)
    {
        var query = TicketsAtivos()
            .Where(t => t.DataPrazo.HasValue && t.DataEntrega.HasValue && ((t.DataEntrega.HasValue && t.DataEntrega.Value <= t.DataPrazo.Value) ||
                 (!t.DataEntrega.HasValue && t.DataPrazo.Value >= DateTime.UtcNow)));

        if (filtro.ProjetoId != Guid.Empty)
        {
            query = query.Where(t => t.ProjetoId == filtro.ProjetoId);
        }
        else if (filtro.UsuarioId != Guid.Empty)
        {
            query = query.Where(t => t.UsuarioResponsavel == filtro.UsuarioId || t.TicketUsuario.Any(u => u.UsuarioId == filtro.UsuarioId));
        }

        return await query.ToListAsync(cancellationToken);
    }

    // ================================ FUNCOES =================================

    public async Task<string> PegarNomeStatusTicketAsync(int statusTicketId, CancellationToken cancellationToken = default) =>
        await _context.StatusTicket
            .Where(x => x.StatusTicketId == statusTicketId)
            .Select(x => x.NomeStatusTicket)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

    public async Task MudarEstadoTicketAsync(int ticketId, int statusTicketId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket.FirstOrDefaultAsync(t => t.TicketId == ticketId && t.Ativo, cancellationToken);
        if (ticket is null)
            return;

        ticket.StatusTicketId = statusTicketId;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AdicionarColaboradorAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket
            .FirstOrDefaultAsync(t => t.TicketId == ticketId && t.Ativo, cancellationToken);
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.UsuarioId == usuarioId && u.Ativo, cancellationToken);

        if (ticket is null || usuario is null || await ColaboradorExisteAsync(ticketId, usuarioId, cancellationToken))
            return;

        ticket.TicketUsuario.Add(new TicketUsuario
        {
            Autor = false,
            TicketId = ticketId,
            UsuarioId = usuarioId
        });
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoverColaboradorAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket
            .Include(t => t.TicketUsuario)
            .FirstOrDefaultAsync(t => t.TicketId == ticketId, cancellationToken);
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, cancellationToken);

        if (ticket is null || usuario is null)
            return;

        var colaborador = ticket.TicketUsuario.FirstOrDefault(u => u.UsuarioId == usuarioId);
        if (colaborador is null)
            return;

        ticket.TicketUsuario.Remove(colaborador);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task TransferirResponsavelAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket.FirstOrDefaultAsync(t => t.TicketId == ticketId && t.Ativo, cancellationToken);
        if (ticket is null)
            return;

        ticket.UsuarioResponsavel = usuarioId;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task EditarNomeAsync(int ticketId, string nome, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket.FindAsync(new object[] { ticketId }, cancellationToken);
        if (ticket is null)
            return;

        ticket.NomeTicket = nome;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task EditarPrioridadeAsync(int ticketId, int prioridade, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket.FindAsync(new object[] { ticketId }, cancellationToken);
        if (ticket is null)
            return;

        ticket.Prioridade = prioridade;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task EditarTipoAsync(int ticketId, int tipo, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Ticket.FindAsync(new object[] { ticketId }, cancellationToken);
        if (ticket is null)
            return;

        ticket.TipoTicketId = tipo;
        await _context.SaveChangesAsync(cancellationToken);
    }
}