using API.Domains;
using API.DTOs.GameficacaoDto;

namespace API.Interfaces;

public interface IGameficacaoRepository
{
    UsuarioGameficacao? ObterPorUsuarioId(Guid usuarioId);

    List<TipoTicket> ListarTiposTicket();

    List<TipoTicketUsuario> ListarTiposTicketPorUsuarioId(Guid usuarioId);

    TipoTicketUsuario? ObterTipoTicketDoUsuario(Guid usuarioId, int tipoTicketId);

    List<DemandaTipoTicketDto> ListarDemandasPorTipoTicket();

    List<TrilhaTreinamento> ListarTrilhasPorTipoTicket(int tipoTicketId);

    void AdicionarGameficacao(UsuarioGameficacao gameficacao);

    void AdicionarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario);

    void AtualizarGameficacao(UsuarioGameficacao gameficacao);

    void AtualizarTipoTicketUsuario(TipoTicketUsuario tipoTicketUsuario);

    void Salvar();
}
