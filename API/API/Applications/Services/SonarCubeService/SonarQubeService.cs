using API.Applications.Conversoes.ConversoesDeDto.ConversoesSonarQubeDto;
using API.DTOs.SonarQubeDto;
using API.DTOs.SonarQubeDto.ListagemDto;
using API.Exceptions;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace API.Applications.Services.SonarCube;

public class SonarQubeService
{
    private const int TamanhoPagina = 500;
    private const int LimiteBuscaSonar = 10_000;

    private readonly HttpClient _http;

    public SonarQubeService(
        HttpClient http,
        IConfiguration config)
    {
        var urlBase = config["SonarQube:UrlBase"];
        var token = config["SonarQube:Token"];

        if (string.IsNullOrWhiteSpace(urlBase))
        {
            throw new InvalidOperationException(
                "SonarQube:UrlBase não configurado.");
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "SonarQube:Token não configurado.");
        }

        _http = http;

        _http.BaseAddress = new Uri(
            $"{urlBase.TrimEnd('/')}/");

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);
    }

    // ============================================================
    // PROJETOS
    // ============================================================

    public async Task CriarProjetoAsync(
        string chave,
        string nome,
        CancellationToken cancellationToken = default)
    {
        using var resposta = await PostAsync(
            "api/projects/create",
            new Dictionary<string, string>
            {
                ["project"] = chave,
                ["name"] = nome
            },
            cancellationToken);

        resposta.Dispose();
    }

    public async Task ExcluirProjetoAsync(
        string chave,
        CancellationToken cancellationToken = default)
    {
        using var resposta = await PostAsync(
            "api/projects/delete",
            new Dictionary<string, string>
            {
                ["project"] = chave
            },
            cancellationToken);

        resposta.Dispose();
    }

    public async Task<string> GerarTokenAnaliseAsync(
        string chave,
        CancellationToken cancellationToken = default)
    {
        var nomeToken = $"skal4ble-{chave}";

        if (nomeToken.Length > 100)
        {
            nomeToken = nomeToken[..100];
        }

        using var documento = await PostAsync(
            "api/user_tokens/generate",
            new Dictionary<string, string>
            {
                ["name"] = nomeToken,
                ["type"] = "PROJECT_ANALYSIS_TOKEN",
                ["projectKey"] = chave
            },
            cancellationToken);

        if (!documento.RootElement.TryGetProperty(
                "token",
                out var propriedadeToken))
        {
            throw new DomainException(
                "O SonarQube não retornou o token de análise.");
        }

        var token = propriedadeToken.GetString();

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new DomainException(
                "O token retornado pelo SonarQube está vazio.");
        }

        return token;
    }

    // ============================================================
    // RESUMO DAS MÉTRICAS
    // ============================================================

    public async Task<ResumoSonarQubeDto> ObterResumoAsync(
        string chave,
        CancellationToken cancellationToken = default)
    {
        ValidarChave(chave);

        var caminho =
            "api/measures/component" +
            $"?component={Uri.EscapeDataString(chave)}" +
            "&metricKeys=bugs,vulnerabilities,code_smells";

        using var documento = await GetAsync(
            caminho,
            cancellationToken);

        var resumo = new ResumoSonarQubeDto();

        if (!documento.RootElement.TryGetProperty(
                "component",
                out var componente))
        {
            return resumo;
        }

        if (!componente.TryGetProperty(
                "measures",
                out var medidas) ||
            medidas.ValueKind != JsonValueKind.Array)
        {
            return resumo;
        }

        foreach (var medida in medidas.EnumerateArray())
        {
            if (!medida.TryGetProperty(
                    "metric",
                    out var propriedadeMetric))
            {
                continue;
            }

            var metric = propriedadeMetric.GetString();
            var valor = ObterValorInteiro(medida);

            switch (metric)
            {
                case "bugs":
                    resumo.Bugs = valor;
                    break;

                case "vulnerabilities":
                    resumo.Vulnerabilidades = valor;
                    break;

                case "code_smells":
                    resumo.CodeSmells = valor;
                    break;
            }
        }

        return resumo;
    }

    // ============================================================
    // ISSUES
    // ============================================================

    public async Task<List<IssueSonarDto>> ListarIssuesAsync(
        string chave,
        CancellationToken cancellationToken = default)
    {
        ValidarChave(chave);

        var resultado =
            new Dictionary<string, IssueSonarDto>(
                StringComparer.OrdinalIgnoreCase);

        await BuscarJanelaAsync(
            chave,
            new DateTime(
                2000,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc),
            DateTime.UtcNow.AddMinutes(1),
            resultado,
            cancellationToken);

        var issues = resultado.Values
            .Where(EhTipoPermitido)
            .OrderBy(issue => issue.DataCriacao)
            .ToList();

        foreach (var issue in issues)
        {
            await EnriquecerIssueComDetalhesDaRegraAsync(
                issue,
                cancellationToken);
        }

        return issues;
    }

    public async Task<List<IssueSonarDto>>
        ListarIssuesPorFuncionarioAsync(
            string chaveSonar,
            string emailFuncionario,
            CancellationToken cancellationToken = default)
    {
        var issues = await ListarIssuesAsync(
            chaveSonar,
            cancellationToken);

        return issues
            .Where(issue =>
                string.Equals(
                    issue.Autor,
                    emailFuncionario,
                    StringComparison.OrdinalIgnoreCase))
            .OrderBy(issue => issue.DataCriacao)
            .ToList();
    }

    // ============================================================
    // PAGINAÇÃO E LIMITE DE 10.000 ISSUES
    // ============================================================

    private async Task BuscarJanelaAsync(
        string chave,
        DateTime inicio,
        DateTime fim,
        Dictionary<string, IssueSonarDto> destino,
        CancellationToken cancellationToken)
    {
        var total = await ContarIssuesAsync(
            chave,
            inicio,
            fim,
            cancellationToken);

        if (total == 0)
        {
            return;
        }

        if (total > LimiteBuscaSonar &&
            fim - inicio > TimeSpan.FromSeconds(2))
        {
            var meio = inicio + (fim - inicio) / 2;

            await BuscarJanelaAsync(
                chave,
                inicio,
                meio,
                destino,
                cancellationToken);

            await BuscarJanelaAsync(
                chave,
                meio,
                fim,
                destino,
                cancellationToken);

            return;
        }

        var totalConsiderado = Math.Min(
            total,
            LimiteBuscaSonar);

        var quantidadePaginas = (int)Math.Ceiling(
            totalConsiderado / (double)TamanhoPagina);

        for (var pagina = 1;
             pagina <= quantidadePaginas;
             pagina++)
        {
            var caminho = MontarUrlIssues(
                chave,
                inicio,
                fim,
                pagina,
                TamanhoPagina);

            using var documento = await GetAsync(
                caminho,
                cancellationToken);

            if (!documento.RootElement.TryGetProperty(
                    "issues",
                    out var issues))
            {
                continue;
            }

            foreach (var item in issues.EnumerateArray())
            {
                var issue =
                    ConversaoSonarQube.ConverterIssueParaDto(item);

                if (!EhTipoPermitido(issue))
                {
                    continue;
                }

                destino[issue.Chave] = issue;
            }
        }
    }

    private async Task<int> ContarIssuesAsync(
        string chave,
        DateTime inicio,
        DateTime fim,
        CancellationToken cancellationToken)
    {
        var caminho = MontarUrlIssues(
            chave,
            inicio,
            fim,
            pagina: 1,
            tamanho: 1);

        using var documento = await GetAsync(
            caminho,
            cancellationToken);

        if (!documento.RootElement.TryGetProperty(
                "paging",
                out var paging))
        {
            return 0;
        }

        if (!paging.TryGetProperty(
                "total",
                out var total))
        {
            return 0;
        }

        return total.TryGetInt32(
            out var quantidade)
            ? quantidade
            : 0;
    }

    private static string MontarUrlIssues(
        string chave,
        DateTime inicio,
        DateTime fim,
        int pagina,
        int tamanho)
    {
        return
            "api/issues/search" +
            $"?componentKeys={Uri.EscapeDataString(chave)}" +
            "&types=BUG,VULNERABILITY,CODE_SMELL" +
            $"&createdAfter={Uri.EscapeDataString(FormatarData(inicio))}" +
            $"&createdBefore={Uri.EscapeDataString(FormatarData(fim))}" +
            $"&ps={tamanho}" +
            $"&p={pagina}" +
            "&s=CREATION_DATE" +
            "&asc=true";
    }

    private static string FormatarData(
        DateTime data)
    {
        return data
            .ToUniversalTime()
            .ToString(
                "yyyy-MM-dd'T'HH:mm:ss",
                CultureInfo.InvariantCulture)
            + "+0000";
    }

    // ============================================================
    // DETALHES DA REGRA
    // ============================================================

    private async Task EnriquecerIssueComDetalhesDaRegraAsync(
        IssueSonarDto issue,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(issue.Regra))
        {
            return;
        }

        var caminho =
            "api/rules/show" +
            $"?key={Uri.EscapeDataString(issue.Regra)}";

        using var documento = await GetAsync(
            caminho,
            cancellationToken);

        if (!documento.RootElement.TryGetProperty(
                "rule",
                out var regra))
        {
            return;
        }

        issue.EsforcoRemediacao =
            ObterTexto(regra, "remediation")
            ?? ObterTexto(regra, "debtRemFnType");

        issue.ComoCorrigir =
            ObterSecaoDescricao(
                regra,
                "how_to_fix")
            ?? ObterSecaoDescricao(
                regra,
                "howToFix");
    }

    // ============================================================
    // HTTP
    // ============================================================

    private async Task<JsonDocument> PostAsync(
        string caminho,
        Dictionary<string, string> campos,
        CancellationToken cancellationToken)
    {
        try
        {
            using var conteudo =
                new FormUrlEncodedContent(campos);

            using var resposta = await _http.PostAsync(
                caminho,
                conteudo,
                cancellationToken);

            return await LerRespostaAsync(resposta);
        }
        catch (HttpRequestException)
        {
            throw new DomainException(
                "Não foi possível conectar ao SonarQube.");
        }
    }

    private async Task<JsonDocument> GetAsync(
        string caminho,
        CancellationToken cancellationToken)
    {
        try
        {
            using var resposta = await _http.GetAsync(
                caminho,
                cancellationToken);

            return await LerRespostaAsync(resposta);
        }
        catch (HttpRequestException)
        {
            throw new DomainException(
                "Não foi possível conectar ao SonarQube.");
        }
    }

    private static async Task<JsonDocument> LerRespostaAsync(
        HttpResponseMessage resposta)
    {
        var corpo =
            await resposta.Content.ReadAsStringAsync();

        if (!resposta.IsSuccessStatusCode)
        {
            throw new DomainException(
                $"SonarQube retornou HTTP " +
                $"{(int)resposta.StatusCode}: " +
                $"{ExtrairErro(corpo)}");
        }

        try
        {
            return JsonDocument.Parse(
                string.IsNullOrWhiteSpace(corpo)
                    ? "{}"
                    : corpo);
        }
        catch (JsonException)
        {
            throw new DomainException(
                "O SonarQube retornou uma resposta JSON inválida.");
        }
    }

    private static string ExtrairErro(
        string corpo)
    {
        try
        {
            using var documento =
                JsonDocument.Parse(corpo);

            if (documento.RootElement.TryGetProperty(
                    "errors",
                    out var erros) &&
                erros.ValueKind == JsonValueKind.Array &&
                erros.GetArrayLength() > 0 &&
                erros[0].TryGetProperty(
                    "msg",
                    out var mensagem))
            {
                return mensagem.GetString()
                    ?? "Erro não especificado.";
            }
        }
        catch
        {
            // Retorna o corpo original abaixo.
        }

        return string.IsNullOrWhiteSpace(corpo)
            ? "Erro não especificado."
            : corpo;
    }

    // ============================================================
    // AUXILIARES
    // ============================================================

    private static void ValidarChave(
        string chave)
    {
        if (string.IsNullOrWhiteSpace(chave))
        {
            throw new DomainException(
                "A chave do projeto SonarQube não foi informada.");
        }
    }

    private static int ObterValorInteiro(
        JsonElement medida)
    {
        if (!medida.TryGetProperty(
                "value",
                out var valor))
        {
            return 0;
        }

        if (valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetInt32(out var numero))
        {
            return numero;
        }

        if (valor.ValueKind == JsonValueKind.String &&
            int.TryParse(
                valor.GetString(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var textoConvertido))
        {
            return textoConvertido;
        }

        return 0;
    }

    private static bool EhTipoPermitido(
        IssueSonarDto issue)
    {
        return EhTipoPermitido(issue.Tipo);
    }

    private static bool EhTipoPermitido(
        string? tipo)
    {
        return string.Equals(
                   tipo,
                   "BUG",
                   StringComparison.OrdinalIgnoreCase)
               ||
               string.Equals(
                   tipo,
                   "VULNERABILITY",
                   StringComparison.OrdinalIgnoreCase)
               ||
               string.Equals(
                   tipo,
                   "CODE_SMELL",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static string? ObterTexto(
        JsonElement elemento,
        string propriedade)
    {
        if (!elemento.TryGetProperty(
                propriedade,
                out var valor))
        {
            return null;
        }

        if (valor.ValueKind is
            JsonValueKind.Null or
            JsonValueKind.Undefined)
        {
            return null;
        }

        return valor.ValueKind switch
        {
            JsonValueKind.String => valor.GetString(),
            JsonValueKind.Number => valor.ToString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Object => valor.ToString(),
            JsonValueKind.Array => valor.ToString(),
            _ => null
        };
    }

    private static string? ObterSecaoDescricao(
        JsonElement regra,
        string chave)
    {
        if (!regra.TryGetProperty(
                "descriptionSections",
                out var secoes) ||
            secoes.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var secao in secoes.EnumerateArray())
        {
            var chaveSecao = ObterTexto(
                secao,
                "key");

            if (string.Equals(
                    chaveSecao,
                    chave,
                    StringComparison.OrdinalIgnoreCase))
            {
                return ObterTexto(
                    secao,
                    "content");
            }
        }

        return null;
    }
}