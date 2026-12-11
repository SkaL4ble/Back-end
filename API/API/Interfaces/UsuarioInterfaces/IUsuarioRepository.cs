using API.Domains;
using API.DTOs.PaginanaoDto;
using API.DTOs.ProjetoDto;
using API.DTOs.UsuarioDto;

namespace API.Interfaces.UsuarioInterfaces
{
    public interface IUsuarioRepository
    {
        Task<List<Usuario>> ListarAsync(FiltroUsuarioDto filtro, CancellationToken cancellationToken = default);
        Task<RespostaPaginadaDto<Usuario>> ListarPaginadoAsync(FiltroUsuarioDto filtro, CancellationToken cancellationToken = default);
        Task<Usuario?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task CadastrarAsync(Usuario usuario, CancellationToken cancellationToken = default);
        Task AtualizarAsync(Usuario usuario, Guid id, CancellationToken cancellationToken = default);
        Task<Usuario?> BuscarEmailAsync(string email, CancellationToken cancellationToken = default);
        Task<Usuario?> BuscarEmailGitHubAsync(string email, CancellationToken cancellationToken = default);
        Task<bool> AtualizarSenhaAsync(Guid id, byte[] senha, CancellationToken cancellationToken = default);
        Task InativarAsync(Guid id, CancellationToken cancellationToken = default);

        //====================== VALIDACOES ===========================
        Task<bool> EmailExistenteAsync(string email, Guid id, CancellationToken cancellationToken = default);
        Task<bool> EmailGitExistenteAsync(string emailGit, Guid id, CancellationToken cancellationToken = default);
    }
}
