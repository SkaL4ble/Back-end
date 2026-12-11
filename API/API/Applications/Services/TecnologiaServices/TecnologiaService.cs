using API.Applications.Conversoes.ConversoesDeDto.ConversaoTecnologiaDto;
using API.Applications.Regras;
using API.Applications.Services.GitHubServices;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.GitHubDto;
using API.DTOs.TecnologiaDto;
using API.Exceptions;
using API.Interfaces.IGitHubInterfaces;
using API.Interfaces.TecnologiaInterfaces;

namespace API.Applications.Services.TecnologiaServices;

public class TecnologiaService
{
    private readonly ITecnologiaRepository _repository;
    private readonly IGitHubLanguagesClient _githubClient;
    private readonly ValidacoesGerais _validacao;
    private readonly ILogger<TecnologiaService> _logger;

    public TecnologiaService(
        ITecnologiaRepository repository,
        IGitHubLanguagesClient githubCliente,
        ValidacoesGerais validacoes,
        ILogger<TecnologiaService> logger)
    {
        _repository = repository;
        _githubClient = githubCliente;
        _validacao = validacoes;
        _logger = logger;
    }

    public async Task<GitHubTecnologiaSyncDto> SincronizarUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var usuario = await _repository.BuscarUsuarioAtivoAsync(usuarioId, cancellationToken)
            ?? throw new DomainException("Usuário não encontrado ou inativo.");

        if (string.IsNullOrWhiteSpace(usuario.NomeUsuarioGit))
        {
            throw new DomainException("O usuário não possui nome de usuário GitHub cadastrado.");
        }

        var snapshot = await _githubClient.ObterLinguagensDoUsuarioAsync(usuario.NomeUsuarioGit, cancellationToken);

        return await CalcularESalvarAsync(
            "usuario",
            usuario.NomeUsuarioGit,
            snapshot.BytesPorLinguagem,
            snapshot.RepositoriosAnalisados,
            (percentuais, token) => _repository.SalvarPercentuaisDoUsuarioAsync(usuarioId, percentuais, token),
            cancellationToken);
    }

    public async Task<GitHubTecnologiaSyncDto> SincronizarProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await _repository.BuscarProjetoAtivoAsync(projetoId, cancellationToken)
            ?? throw new DomainException("Projeto não encontrado ou inativo.");

        if (!TentarLerRepositorio(projeto.LinkRepositorio, out var proprietario, out var nomeRepositorio))
        {
            throw new DomainException("O link do projeto deve apontar para um repositório GitHub válido.");
        }

        var linguagens = await _githubClient.ObterLinguagensDoRepositorioAsync(proprietario, nomeRepositorio, cancellationToken);

        // Diagnóstico: confirma exatamente quais linguagens e bytes vieram da API do GitHub.
        _logger.LogInformation(
            "GitHub retornou para o repositório {Repositorio}: {Linguagens}",
            $"{proprietario}/{nomeRepositorio}",
            string.Join(", ", linguagens
                .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .Select(x => $"{x.Key}={x.Value}")));

        return await CalcularESalvarAsync(
            "projeto",
            $"{proprietario}/{nomeRepositorio}",
            linguagens,
            linguagens.Count > 0 ? 1 : 0,
            (percentuais, token) => _repository.SalvarPercentuaisDoProjetoAsync(projetoId, percentuais, token),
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
        var tecnologias = await _repository.ListarTecnologiasAsync(cancellationToken);

        // Chave = nome canônico, já com aliases ("HTML5" -> "HTML", "SCSS" -> "CSS"...)
        var porNome = tecnologias
            .GroupBy(t => CalculoTecnologiaGit.Normalizar(t.NomeTecnologia), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var bytesTotais = bytesPorLinguagem.Values
            .Where(bytes => bytes > 0)
            .Sum(bytes => (decimal)bytes);

        // Soma os bytes por tecnologia: duas linguagens do GitHub podem virar a mesma tecnologia
        var bytesPorTecnologia = new Dictionary<int, (Tecnologia Tecnologia, decimal Bytes)>();
        var semCorrespondencia = new List<string>();

        foreach (var (nome, bytes) in bytesPorLinguagem.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (bytes <= 0)
                continue;

            if (!porNome.TryGetValue(CalculoTecnologiaGit.Normalizar(nome), out var tecnologia))
            {
                semCorrespondencia.Add(nome);
                continue;
            }

            var atual = bytesPorTecnologia.TryGetValue(tecnologia.TecnologiaId, out var existente)
                ? existente.Bytes
                : 0m;

            bytesPorTecnologia[tecnologia.TecnologiaId] = (tecnologia, atual + bytes);
        }

        var percentuais = new Dictionary<int, decimal>();
        var resultado = new List<GitHubTecnologiaPercentualDto>();

        if (bytesTotais > 0)
        {
            foreach (var (tecnologiaId, item) in bytesPorTecnologia
                         .OrderBy(x => x.Value.Tecnologia.NomeTecnologia, StringComparer.OrdinalIgnoreCase))
            {
                var percentual = decimal.Round(item.Bytes * 100m / bytesTotais, 2, MidpointRounding.AwayFromZero);

                percentuais[tecnologiaId] = percentual;

                resultado.Add(ConversaoTecnologia.ConverterParaGitHubPercentualDto(item.Tecnologia, percentual));
            }
        }

        _logger.LogInformation(
            "GitHub ({Alvo} {Identificador}): {Repos} repositório(s). Bytes por linguagem: {Bytes}",
            alvo,
            identificador,
            repositoriosAnalisados,
            string.Join(", ", bytesPorLinguagem.Select(x => $"{x.Key}={x.Value}")));

        if (semCorrespondencia.Count > 0)
        {
            _logger.LogWarning(
                "GitHub ({Alvo} {Identificador}): linguagens sem tecnologia cadastrada: {Linguagens}",
                alvo,
                identificador,
                string.Join(", ", semCorrespondencia));
        }

        await salvar(percentuais, cancellationToken);

        return ConversaoTecnologia.ConverterParaGitHubSyncDto(alvo, identificador, repositoriosAnalisados, bytesTotais, resultado, semCorrespondencia);
    }

    private static bool TentarLerRepositorio(string link, out string proprietario, out string nomeRepositorio)
    {
        proprietario = string.Empty;
        nomeRepositorio = string.Empty;

        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var partes = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (partes.Length < 2)
            return false;

        proprietario = Uri.UnescapeDataString(partes[0]);
        nomeRepositorio = Uri.UnescapeDataString(partes[1]);

        if (nomeRepositorio.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            nomeRepositorio = nomeRepositorio[..^4];
        }

        return !string.IsNullOrWhiteSpace(proprietario) && !string.IsNullOrWhiteSpace(nomeRepositorio);
    }
}
