using API.Domains;
using API.DTOs.GameficacaoDto;

namespace API.Interfaces.GameficacaoInterfaces;

public interface IGameficacaoRepository
{
    Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<UsuarioGameficacao?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<List<TipoTicket>> ListarTiposTicketAsync(CancellationToken cancellationToken = default);
    Task<List<TipoTicketUsuario>> ListarTiposTicketPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<TipoTicketUsuario?> ObterTipoTicketDoUsuarioAsync(Guid usuarioId, int tipoTicketId, CancellationToken cancellationToken = default);
    Task<List<DemandaTipoTicketDto>> ListarDemandasPorTipoTicketAsync(CancellationToken cancellationToken = default);
    Task<List<TrilhaTreinamento>> ListarTrilhasPorTipoTicketAsync(int tipoTicketId, CancellationToken cancellationToken = default);

    void AdicionarGameficacao(UsuarioGameficacao gameficacao);
    void AdicionarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario);
    void AtualizarGameficacao(UsuarioGameficacao gameficacao);
    void AtualizarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario);
    Task<int> SalvarAsync(CancellationToken cancellationToken = default);
}
