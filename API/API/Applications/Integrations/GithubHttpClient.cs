using System.Text.Json;

namespace API.Applications.Integrations
{
    public class GitHubHttpClient : ClienteHttpBase
    {
        protected override string NomeSistema => "GitHub";

        public GitHubHttpClient(HttpClient http) : base(http)
        {
            Http.BaseAddress = new Uri("https://api.github.com/");
            Http.DefaultRequestHeaders.UserAgent.ParseAdd("SkaL4ble-App"); // o GitHub exige User-Agent
            Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        }

        protected override string ExtrairErro(string corpo)
        {
            try
            {
                using var doc = JsonDocument.Parse(corpo);
                return doc.RootElement.GetProperty("message").GetString() ?? corpo;
            }
            catch
            {
                return string.IsNullOrWhiteSpace(corpo) ? "erro desconhecido" : corpo;
            }
        }

        public Task<JsonDocument> ObterLinguagensAsync(string owner, string repo, string token) =>
            GetAsync($"repos/{owner}/{repo}/languages", token);

        public Task<JsonDocument> ListarCommitsAsync(string owner, string repo, string token, int pagina) =>
            GetAsync($"repos/{owner}/{repo}/commits?per_page=100&page={pagina}", token);

        public Task<JsonDocument> ObterCommitAsync(string owner, string repo, string sha, string token) =>
            GetAsync($"repos/{owner}/{repo}/commits/{sha}", token);
    }
}