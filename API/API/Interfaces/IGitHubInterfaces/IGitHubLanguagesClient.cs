using API.Applications.Services.GitHubServices;

namespace API.Interfaces.IGitHubInterfaces
{
    public interface IGitHubLanguagesClient
    {
        Task<GitHubLanguageSnapshot> ObterLinguagensDoUsuarioAsync(
    string nomeUsuarioGit,
    CancellationToken cancellationToken = default);

        Task<Dictionary<string, long>> ObterLinguagensDoRepositorioAsync(
            string proprietario,
            string nomeRepositorio,
            CancellationToken cancellationToken = default);
    }
}
