namespace API.DTOs.ProjetoDto
{
    public class FiltroProjetoDto
    {
        public Guid? UsuarioId { get; set; }
        public int? StatusId { get; set; }
        public int? TipoId { get; set; }

        public int Pagina { get; set; } = 1;
        public int TotalPagina { get; set; } = 5;
        public string? Procurar { get; set; }
        public string? CriadoEm { get; set; }
        public string? Deadline { get; set; }
        public string? Usuarios { get; set; }
    }
}
