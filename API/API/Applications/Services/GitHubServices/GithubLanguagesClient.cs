using API.Interfaces.IGitHubInterfaces;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace API.Applications.Services.GitHubServices;

public sealed class GitHubLanguagesClient(HttpClient httpClient) : IGitHubLanguagesClient
{
    private static readonly Uri GitHubApiBaseAddress = new("https://api.github.com/");
    private const int RepositoriosPorPagina = 100;
    private const int ConcorrenciaLinguagens = 4;

    public async Task<GitHubLanguageSnapshot> ObterLinguagensDoUsuarioAsync(
        string nomeUsuarioGit,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nomeUsuarioGit))
            throw new ArgumentException("O nome do usuário GitHub é obrigatório.", nameof(nomeUsuarioGit));

        var repositorios = new List<RepositorioGitHub>();
        for (var pagina = 1; ; pagina++)
        {
            var caminho = $"users/{Uri.EscapeDataString(nomeUsuarioGit.Trim())}/repos?type=owner&per_page={RepositoriosPorPagina}&page={pagina}";
            var repositoriosDaPagina = await ObterJsonAsync<List<RepositorioGitHub>>(caminho, cancellationToken)
                ?? new List<RepositorioGitHub>();

            repositorios.AddRange(repositoriosDaPagina.Where(repo => !repo.Fork && !repo.Archived));
            if (repositoriosDaPagina.Count < RepositoriosPorPagina)
                break;
        }

        var totalPorLinguagem = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var repositoriosAnalisados = 0;

        foreach (var lote in repositorios.Chunk(ConcorrenciaLinguagens))
        {
            var respostas = await Task.WhenAll(
                lote.Select(repo => TentarObterLinguagensAsync(repo, cancellationToken)));

            foreach (var linguagens in respostas)
            {
                if (linguagens is null)
                    continue;

                repositoriosAnalisados++;
                SomarLinguagens(totalPorLinguagem, linguagens);
            }
        }

        return new GitHubLanguageSnapshot(totalPorLinguagem, repositoriosAnalisados);
    }

    public async Task<Dictionary<string, long>> ObterLinguagensDoRepositorioAsync(
        string proprietario,
        string nomeRepositorio,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(proprietario) || string.IsNullOrWhiteSpace(nomeRepositorio))
            throw new ArgumentException("Informe o proprietário e o nome do repositório GitHub.");

        var caminho = $"repos/{Uri.EscapeDataString(proprietario)}/{Uri.EscapeDataString(nomeRepositorio)}/languages";
        return await ObterJsonAsync<Dictionary<string, long>>(caminho, cancellationToken)
            ?? new Dictionary<string, long>();
    }

    private async Task<Dictionary<string, long>?> TentarObterLinguagensAsync(
        RepositorioGitHub repositorio,
        CancellationToken cancellationToken)
    {
        try
        {
            return await ObterLinguagensDoRepositorioAsync(
                repositorio.Owner.Login,
                repositorio.Name,
                cancellationToken);
        }
        catch (GitHubApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // O repositório pode ter sido removido ou tornado privado depois da listagem.
            return null;
        }
    }

    private async Task<T?> ObterJsonAsync<T>(string caminho, CancellationToken cancellationToken)
    {
        var uri = Uri.TryCreate(caminho, UriKind.Absolute, out var uriAbsoluta)
            ? uriAbsoluta
            : new Uri(httpClient.BaseAddress ?? GitHubApiBaseAddress, caminho);

        using var requisicao = new HttpRequestMessage(HttpMethod.Get, uri);
        // O GitHub exige User-Agent em toda chamada REST. Incluímos por requisição
        // caso o HttpClient recebido não tenha os cabeçalhos configurados na DI.
        if (httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
            requisicao.Headers.UserAgent.ParseAdd("SkaL4ble-Backend/1.0");

        using var resposta = await httpClient.SendAsync(
            requisicao,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!resposta.IsSuccessStatusCode)
        {
            var corpoErro = await resposta.Content.ReadAsStringAsync(cancellationToken);
            var detalhe = ExtrairDetalheErro(corpoErro);
            var limiteAtingido = resposta.StatusCode == HttpStatusCode.TooManyRequests ||
                (resposta.StatusCode == HttpStatusCode.Forbidden &&
                 ((resposta.Headers.TryGetValues("X-RateLimit-Remaining", out var restantes) &&
                   restantes.FirstOrDefault() == "0") ||
                  resposta.Headers.Contains("Retry-After") ||
                  (detalhe?.Contains("rate limit", StringComparison.OrdinalIgnoreCase) ?? false)));
            throw new GitHubApiException(resposta.StatusCode, limiteAtingido, detalhe);
        }

        return await resposta.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }

    private static string? ExtrairDetalheErro(string corpoErro)
    {
        if (string.IsNullOrWhiteSpace(corpoErro))
            return null;

        try
        {
            using var documento = JsonDocument.Parse(corpoErro);
            if (documento.RootElement.TryGetProperty("message", out var mensagem) &&
                mensagem.ValueKind == JsonValueKind.String)
                return LimitarDetalhe(mensagem.GetString());
        }
        catch (JsonException)
        {
            // Algumas respostas de proxy não são JSON; nesse caso, usamos o corpo truncado.
        }

        return LimitarDetalhe(corpoErro);
    }

    private static string? LimitarDetalhe(string? detalhe)
    {
        if (string.IsNullOrWhiteSpace(detalhe))
            return null;

        var linhaUnica = detalhe.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return linhaUnica.Length <= 400 ? linhaUnica : linhaUnica[..400];
    }

    private static void SomarLinguagens(
        IDictionary<string, long> totais,
        IReadOnlyDictionary<string, long> linguagens)
    {
        foreach (var (nome, bytes) in linguagens)
        {
            if (bytes <= 0)
                continue;

            totais[nome] = totais.TryGetValue(nome, out var atual)
                ? checked(atual + bytes)
                : bytes;
        }
    }

    private sealed class RepositorioGitHub
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("fork")]
        public bool Fork { get; init; }

        [JsonPropertyName("archived")]
        public bool Archived { get; init; }

        [JsonPropertyName("owner")]
        public ProprietarioGitHub Owner { get; init; } = new();
    }

    private sealed class ProprietarioGitHub
    {
        [JsonPropertyName("login")]
        public string Login { get; init; } = string.Empty;
    }
}
