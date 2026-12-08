namespace API.Applications.Services.GitHubServices;

public sealed class GitHubLanguageSnapshot
{
    public GitHubLanguageSnapshot(
        IReadOnlyDictionary<string, long> bytesPorLinguagem,
        int repositoriosAnalisados)
    {
        BytesPorLinguagem = bytesPorLinguagem;
        RepositoriosAnalisados = repositoriosAnalisados;
    }

    public IReadOnlyDictionary<string, long> BytesPorLinguagem { get; }

    public int RepositoriosAnalisados { get; }
}
