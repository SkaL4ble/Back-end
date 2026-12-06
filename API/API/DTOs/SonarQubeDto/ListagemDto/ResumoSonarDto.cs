namespace API.DTOs.SonarQubeDto.ListagemDto;

public sealed class ResumoSonarQubeDto
{
    public int Bugs { get; set; }
    public int Vulnerabilidades { get; set; }
    public int CodeSmells { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
