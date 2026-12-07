using API.Domains;
using API.DTOs.TicketDto;

namespace API.Interfaces.TicketInterfaces;

public interface ITicketRepository
{
    // ================================= CRUD =================================
    Task<Ticket?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task AdicionarTicketAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task AtualizarTicketAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task DeletarTicketAsync(Ticket ticket, CancellationToken cancellationToken = default);

    // ================================ VALIDACOES ================================
    Task<Usuario?> ObterUsuarioPorIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<bool> ColaboradorExisteAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<bool> UsuarioParticipaDoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default);
    Task<bool> UsuarioParticipaDoTicketAsync(Guid usuarioId, int ticketId, CancellationToken cancellationToken = default);
    Task<List<Guid>> ListarProjetoIdsDoUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    // ================================ CONSULTAS =================================
    Task<List<Ticket>> ListarTicketsAsync(CancellationToken cancellationToken = default);
    Task<List<Ticket>> ListarTicketsAsync(FiltroTicketDto filtro, CancellationToken cancellationToken = default);
    Task<List<Ticket>> ListarTicketsAsync(FiltroTicketDto filtro, IReadOnlyCollection<Guid> projetosPermitidos, CancellationToken cancellationToken = default);
    Task<List<Usuario>> ListarColaboradoresAsync(int ticketId, CancellationToken cancellationToken = default);
    Task<List<Ticket>> ListarTicketsPorPeriodoAsync(DateTime dataInicio, DateTime dataFim, CancellationToken cancellationToken = default);
    Task<List<Ticket>> ListarTicketsForaDoPrazoAsync(FiltroTicketForaOuDentro filtro, CancellationToken cancellationToken = default);
    Task<List<Ticket>> ListarTicketsDentroDoPrazoAsync(FiltroTicketForaOuDentro filtro, CancellationToken cancellationToken = default);

    // ================================ FUNCOES =================================
    Task<string> PegarNomeStatusTicketAsync(int statusTicketId, CancellationToken cancellationToken = default);
    Task MudarEstadoTicketAsync(int ticketId, int statusTicketId, CancellationToken cancellationToken = default);
    Task AdicionarColaboradorAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task RemoverColaboradorAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task TransferirResponsavelAsync(int ticketId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task EditarNomeAsync(int ticketId, string nome, CancellationToken cancellationToken = default);
    Task EditarPrioridadeAsync(int ticketId, int prioridade, CancellationToken cancellationToken = default);
    Task EditarTipoAsync(int ticketId, int tipo, CancellationToken cancellationToken = default);
}