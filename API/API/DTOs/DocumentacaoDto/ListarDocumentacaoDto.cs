namespace API.DTOs.DocumentacaoDto;

public class ListarDocumentacaoDto
{
    public int DocumentacaoId { get; set; }
    public Guid ProjetoId { get; set; }
    public string Documentacao { get; set; } = null!;
}
