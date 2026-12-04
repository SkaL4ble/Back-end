namespace API.DTOs.DocumentacaoDto
{
    public class ListarDocumentacoesPorProjeto
    {
        public int DocumentacaoId { get; set; }
        public string Documentacao { get; set; } = null!;
    }
}
