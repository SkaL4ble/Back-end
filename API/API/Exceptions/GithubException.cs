using System.Net;

public sealed class GitHubApiException : Exception
{
    public GitHubApiException(HttpStatusCode statusCode, bool limiteAtingido)
        : base(limiteAtingido
            ? "O limite de chamadas da API do GitHub foi atingido. Configure um token ou tente novamente mais tarde."
            : statusCode == HttpStatusCode.NotFound
                ? "O repositório ou perfil GitHub não foi encontrado ou não está acessível."
                : "A API do GitHub não conseguiu concluir a consulta.")
    {
        StatusCode = statusCode;
        LimiteAtingido = limiteAtingido;
    }

    public HttpStatusCode StatusCode { get; }

    public bool LimiteAtingido { get; }
}