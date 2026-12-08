namespace API.DTOs.GitHubDto;

public sealed class GitHubTecnologiaPercentualDto
{
    public int TecnologiaId { get; init; }

    public string NomeTecnologia { get; init; } = string.Empty;

    public decimal PercentualGitHub { get; init; }
}
