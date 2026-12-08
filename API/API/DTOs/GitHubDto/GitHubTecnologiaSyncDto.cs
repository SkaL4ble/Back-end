namespace API.DTOs.GitHubDto;

public sealed class GitHubTecnologiaSyncDto
{
    public string Alvo { get; init; } = string.Empty;

    public string IdentificadorGitHub { get; init; } = string.Empty;

    public int RepositoriosAnalisados { get; init; }

    public long BytesAnalisados { get; init; }

    public DateTime SincronizadoEmUtc { get; init; }

    public List<GitHubTecnologiaPercentualDto> Tecnologias { get; init; } = new();

    public List<string> LinguagensSemTecnologiaCadastrada { get; init; } = new();
}
