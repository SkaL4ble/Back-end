using API.Applications.Integrations;
using System.Net.Http.Headers;
using System.Text.Json;

namespace API.Applications.Http;

public class SonarQubeHttpClient : ClienteHttpBase
{
    private readonly string _token;

    protected override string NomeSistema => "SonarQube";

    public SonarQubeHttpClient(HttpClient http, IConfiguration config) : base(http)
    {
        var urlBase = config["SonarQube:UrlBase"]
            ?? throw new InvalidOperationException("SonarQube:UrlBase não configurado");
        _token = config["SonarQube:Token"]
            ?? throw new InvalidOperationException("SonarQube:Token não configurado");

        Http.BaseAddress = new Uri(urlBase.TrimEnd('/') + "/");
    }

    protected override string ExtrairErro(string corpo)
    {
        try
        {
            using var doc = JsonDocument.Parse(corpo);
            return doc.RootElement.GetProperty("errors")[0].GetProperty("msg").GetString() ?? corpo;
        }
        catch
        {
            return string.IsNullOrWhiteSpace(corpo) ? "erro desconhecido" : corpo;
        }
    }

    // ===== Projetos =====
    public async Task CriarProjetoAsync(string chave, string nome) =>
        (await PostAsync("api/projects/create", new() { ["project"] = chave, ["name"] = nome }, _token)).Dispose();

    public async Task ExcluirProjetoAsync(string chave) =>
        (await PostAsync("api/projects/delete", new() { ["project"] = chave }, _token)).Dispose();

    public Task<JsonDocument> GerarTokenAnaliseAsync(string chave, string nomeToken) =>
        PostAsync("api/user_tokens/generate", new()
        {
            ["name"] = nomeToken,
            ["type"] = "PROJECT_ANALYSIS_TOKEN",
            ["projectKey"] = chave
        }, _token);

    // ===== Issues / medidas / regras =====
    public Task<JsonDocument> BuscarIssuesAsync(string chave, string de, string ate, int pagina, int tamanho) =>
        GetAsync($"api/issues/search?componentKeys={Uri.EscapeDataString(chave)}" +
                 $"&createdAfter={Uri.EscapeDataString(de)}" +
                 $"&createdBefore={Uri.EscapeDataString(ate)}" +
                 $"&ps={tamanho}&p={pagina}", _token);

    public Task<JsonDocument> ObterMedidasAsync(string chave, string metricas) =>
        GetAsync($"api/measures/component?component={Uri.EscapeDataString(chave)}&metricKeys={metricas}", _token);

    public Task<JsonDocument> ObterRegraAsync(string regra) =>
        GetAsync($"api/rules/show?key={Uri.EscapeDataString(regra)}", _token);
}