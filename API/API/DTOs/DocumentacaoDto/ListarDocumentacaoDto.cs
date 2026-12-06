namespace API.DTOs.DocumentacaoDto;

public class ListarDocumentacaoDto
{
    public Guid ProjetoId { get; set; }
    public int DocumentacaoId { get; set; }
    public string Documentacao { get; set; } = null!;
}
