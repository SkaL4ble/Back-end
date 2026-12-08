using API.Domains;
using API.DTOs.GitHubDto;
using API.Exceptions;
using API.Interfaces.IGitHubInterfaces;

namespace API.Applications.Services.GitHubServices;

public sealed class GitHubTecnologiaService(
    IGitHubLanguagesClient githubClient,
    IGitHubTecnologiaRepository repository)
{
    public async Task<GitHubTecnologiaSyncDto> SincronizarUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await repository.BuscarUsuarioAtivoAsync(usuarioId, cancellationToken)
            ?? throw new DomainException("Usuário não encontrado ou inativo.");
        if (string.IsNullOrWhiteSpace(usuario.NomeUsuarioGit))
            throw new DomainException("O usuário não possui nome de usuário GitHub cadastrado.");

        var snapshot = await githubClient.ObterLinguagensDoUsuarioAsync(
            usuario.NomeUsuarioGit,
            cancellationToken);
        return await CalcularESalvarAsync(
            "usuario",
            usuario.NomeUsuarioGit,
            snapshot.BytesPorLinguagem,
            snapshot.RepositoriosAnalisados,
            (percentuais, token) => repository.SalvarPercentuaisDoUsuarioAsync(usuarioId, percentuais, token),
            cancellationToken);
    }

    public async Task<GitHubTecnologiaSyncDto> SincronizarProjetoAsync(
        Guid projetoId,
        CancellationToken cancellationToken = default)
    {
        var projeto = await repository.BuscarProjetoAtivoAsync(projetoId, cancellationToken)
            ?? throw new DomainException("Projeto não encontrado ou inativo.");
        if (!TentarLerRepositorio(projeto.LinkRepositorio, out var proprietario, out var nomeRepositorio))
            throw new DomainException("O link do projeto deve apontar para um repositório GitHub válido.");

        var linguagens = await githubClient.ObterLinguagensDoRepositorioAsync(
            proprietario,
            nomeRepositorio,
            cancellationToken);
        return await CalcularESalvarAsync(
            "projeto",
            $"{proprietario}/{nomeRepositorio}",
            linguagens,
            linguagens.Count > 0 ? 1 : 0,
            (percentuais, token) => repository.SalvarPercentuaisDoProjetoAsync(projetoId, percentuais, token),
            cancellationToken);
    }

    private async Task<GitHubTecnologiaSyncDto> CalcularESalvarAsync(
        string alvo,
        string identificador,
        IReadOnlyDictionary<string, long> bytesPorLinguagem,
        int repositoriosAnalisados,
        Func<IReadOnlyDictionary<int, decimal>, CancellationToken, Task> salvar,
        CancellationToken cancellationToken)
    {
        var tecnologias = await repository.ListarTecnologiasAsync(cancellationToken);
        var porNome = tecnologias
            .GroupBy(t => Normalizar(t.NomeTecnologia), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var bytesTotais = bytesPorLinguagem.Values.Where(bytes => bytes > 0).Sum(bytes => (decimal)bytes);
        var percentuais = new Dictionary<int, decimal>();
        var resultado = new List<GitHubTecnologiaPercentualDto>();
        var semCorrespondencia = new List<string>();

        if (bytesTotais > 0)
        {
            foreach (var (nome, bytes) in bytesPorLinguagem.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
            {
                if (bytes <= 0)
                    continue;
                if (!porNome.TryGetValue(Normalizar(nome), out var tecnologia))
                {
                    semCorrespondencia.Add(nome);
                    continue;
                }

                var percentual = decimal.Round((decimal)bytes * 100m / bytesTotais, 2, MidpointRounding.AwayFromZero);
                percentuais[tecnologia.TecnologiaId] = percentual;
                resultado.Add(new GitHubTecnologiaPercentualDto
                {
                    TecnologiaId = tecnologia.TecnologiaId,
                    NomeTecnologia = tecnologia.NomeTecnologia,
                    PercentualGitHub = percentual
                });
            }
        }

        await salvar(percentuais, cancellationToken);

        return new GitHubTecnologiaSyncDto
        {
            Alvo = alvo,
            IdentificadorGitHub = identificador,
            RepositoriosAnalisados = repositoriosAnalisados,
            BytesAnalisados = (long)bytesTotais,
            SincronizadoEmUtc = DateTime.UtcNow,
            Tecnologias = resultado,
            LinguagensSemTecnologiaCadastrada = semCorrespondencia
        };
    }

    private static string Normalizar(string nome) => nome.Trim().ToUpperInvariant();

    private static bool TentarLerRepositorio(string link, out string proprietario, out string nomeRepositorio)
    {
        proprietario = string.Empty;
        nomeRepositorio = string.Empty;
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
            return false;

        var partes = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length < 2)
            return false;

        proprietario = Uri.UnescapeDataString(partes[0]);
        nomeRepositorio = Uri.UnescapeDataString(partes[1]);
        if (nomeRepositorio.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            nomeRepositorio = nomeRepositorio[..^4];

        return !string.IsNullOrWhiteSpace(proprietario) && !string.IsNullOrWhiteSpace(nomeRepositorio);
    }
}
