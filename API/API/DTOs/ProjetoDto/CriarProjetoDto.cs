namespace API.DTOs.ProjetoDto
{
    public class CriarProjetoDto
    {
        public Guid? ProjetoId { get; set; } = null;
        public string? Nome { get; set; }
        public string? Descricao { get; set; } = null!;
        public string? LinkRepositorio { get; set; } = null!;
        public int WorkflowId { get; set; } = 1;
        public int StatusId { get; set; } = 1;
        public int TipoId { get; set; }
        public DateTime? Prazo { get; set; }
        public List<int> TecnologiasIds { get; set; } = new List<int>();
        public List<string> Documentacoes { get; set; } = new List<string>();
        public List<Guid?> UsuariosId { get; set; } = null;
    }
}
