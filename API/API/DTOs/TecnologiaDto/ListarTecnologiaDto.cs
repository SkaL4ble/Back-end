namespace API.DTOs.TecnologiaDto
{
    public class ListarTecnologiaDto
    {
        public int TecnologiaId { get; set; }
        public string NomeTecnologia { get; set; } = null!;
        public decimal? PercentualGitHub { get; set; }
    }
}
