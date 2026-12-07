namespace API.DTOs.UsuarioDto
{
    public class CriarUsuarioDto
    {
        public string NomeUsuario { get; set; } = null!;
        public string NomeGit { get; set; } = null!;

        public string EmailPessoal { get; set; } = null!;

        public string EmailGit { get; set; } = null!;

        public DateTime? DataAdmissao { get; set; }

        public int CargoId { get; set; }

        public int AtuacaoId { get; set; }

    }
}