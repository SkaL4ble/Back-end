using API.Applications.Integrations;

namespace API.Applications.Services.GitHubServices
{
    public class GithubService
    {
        private readonly GitHubHttpClient _client;

        // Ideal: vir da tabela Tecnologia
        private static readonly Dictionary<string, string> Extensoes = new()
        {
            [".cs"] = "C#",
            [".ts"] = "TypeScript",
            [".tsx"] = "TypeScript",
            [".js"] = "JavaScript",
            [".jsx"] = "JavaScript",
            [".sql"] = "SQL",
            [".css"] = "CSS",
            [".html"] = "HTML",
            [".py"] = "Python",
            [".java"] = "Java"
        };

        public GithubService(GitHubHttpClient client) => _client = client;

        // Linguagens do projeto em porcentagem
        public async Task<Dictionary<string, double>> ObterLinguagensAsync(string owner, string repo, string token)
        {
            using var doc = await _client.ObterLinguagensAsync(owner, repo, token);

            var bytes = doc.RootElement.EnumerateObject()
                .ToDictionary(p => p.Name, p => p.Value.GetInt64());

            var total = bytes.Values.Sum();
            return total == 0
                ? new()
                : bytes.ToDictionary(x => x.Key, x => Math.Round(x.Value * 100.0 / total, 2));
        }

        // Linhas adicionadas por tecnologia, agrupadas pelo e-mail do autor do commit
        public async Task<Dictionary<string, Dictionary<string, int>>> ObterLinhasPorEmailAsync(
            string owner, string repo, string token)
        {
            var resultado = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);

            for (var pagina = 1; ; pagina++)
            {
                using var lista = await _client.ListarCommitsAsync(owner, repo, token, pagina);
                var commits = lista.RootElement.EnumerateArray().ToList();
                if (commits.Count == 0) break;

                foreach (var c in commits)
                {
                    if (c.GetProperty("parents").GetArrayLength() > 1) continue; // ignora merge

                    var sha = c.GetProperty("sha").GetString()!;
                    var email = c.GetProperty("commit").GetProperty("author").GetProperty("email").GetString()!;

                    using var detalhe = await _client.ObterCommitAsync(owner, repo, sha, token);
                    if (!detalhe.RootElement.TryGetProperty("files", out var arquivos)) continue;

                    foreach (var f in arquivos.EnumerateArray())
                    {
                        var ext = Path.GetExtension(f.GetProperty("filename").GetString()!).ToLowerInvariant();
                        if (!Extensoes.TryGetValue(ext, out var tecnologia)) continue;

                        if (!resultado.TryGetValue(email, out var porTec))
                            resultado[email] = porTec = new();

                        porTec[tecnologia] = porTec.GetValueOrDefault(tecnologia) + f.GetProperty("additions").GetInt32();
                    }
                }
            }
            return resultado;
        }
    }
}
