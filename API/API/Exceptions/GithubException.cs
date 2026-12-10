using System.Net;

namespace API.Applications.Services.GitHubServices;

public sealed class GitHubApiException : Exception
{
    public GitHubApiException(HttpStatusCode statusCode, bool limiteAtingido, string? detalhe)
        : base(CriarMensagem(statusCode, limiteAtingido, detalhe))
    {
        StatusCode = statusCode;
        LimiteAtingido = limiteAtingido;
        Detalhe = detalhe;
    }

    public HttpStatusCode StatusCode { get; }

    public bool LimiteAtingido { get; }

    public string? Detalhe { get; }

    private static string CriarMensagem(HttpStatusCode statusCode, bool limiteAtingido, string? detalhe)
    {
        var motivo = limiteAtingido
            ? "O limite de chamadas da API do GitHub foi atingido. Configure um token ou tente novamente mais tarde."
            : statusCode == HttpStatusCode.NotFound
                ? "O repositório ou perfil GitHub não foi encontrado ou não está acessível."
                : "A API do GitHub não conseguiu concluir a consulta.";

        var status = $"GitHub HTTP {(int)statusCode} ({statusCode})";
        return string.IsNullOrWhiteSpace(detalhe)
            ? $"{motivo} {status}."
            : $"{motivo} {status}: {detalhe}";
    }
}
