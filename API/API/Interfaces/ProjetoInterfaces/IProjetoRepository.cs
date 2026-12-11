using API.Domains;
using API.DTOs.PaginanaoDto;
using API.DTOs.ProjetoDto;
using Microsoft.EntityFrameworkCore.Storage;

namespace API.Interfaces.ProjetoInterfaces;

public interface IProjetoRepository
{
    // ================================= CRUD =================================
    Task<Projeto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task CadastrarProjetoAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task AtualizarProjetoAsync(Guid id, Projeto projeto, CancellationToken cancellationToken = default);
    Task DeletarProjetoAsync(Guid id, CancellationToken cancellationToken = default);

    // ================================ LISTAGEM =================================
    Task<RespostaPaginadaDto<Projeto>> ListarProjetosAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default);
    Task<RespostaPaginadaDto<Projeto>> ListarProjetosDoUsuarioAsync(Guid usuarioId, FiltroProjetoDto filtro, CancellationToken cancellationToken = default);
    Task<List<Projeto>> ListarProjetosForaDoPrazoAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default);
    Task<List<Projeto>> ListarProjetosDentroDoPrazoAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default);

    // ================================ VALIDAÇÕES =================================
    Task<bool> NomeProjetoExisteAsync(string nome, Guid? idIgnorado = null, CancellationToken cancellationToken = default);
    Task<bool> LinkRepositorioExisteAsync(string linkRepositorio, Guid? idIgnorado = null, CancellationToken cancellationToken = default);
    Task<bool> UsuarioEstaAssociadoAoProjetoPorNomeAsync(Guid usuarioId, string nomeProjeto, CancellationToken cancellationToken = default);
    Task<bool> UsuarioEstaAssociadoAoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default);
    Task<bool> UsuarioEstaAssociadoAoProjetoPorIdAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default);
    Task<bool> ProjetoPossuiColaboradoresAsync(Guid projetoId, CancellationToken cancellationToken = default);

    // ================================ FUNCOES =================================
    Task AtualizarColaboradoresAsync(Guid projetoId, IEnumerable<Guid?> usuariosIds, CancellationToken cancellationToken = default);
    Task<string?> ObterLinkRepositorioPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AssociarUsuarioAoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default);
    Task DesassociarUsuarioDoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> ObterTransacaoBancoAsync(CancellationToken cancellationToken = default);
}
