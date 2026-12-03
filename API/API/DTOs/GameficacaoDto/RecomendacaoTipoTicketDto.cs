namespace API.DTOs.GameficacaoDto
{
    public class RecomendacaoTipoTicketDto
    {
        public int TipoTicketId { get; set; }

        public string NomeTipoTicket { get; set; } = string.Empty;

        public int NivelAtual { get; set; }

        public int QuantidadeTicketsRelacionados { get; set; }

        public int QuantidadeProjetosRelacionados { get; set; }

        public decimal PontuacaoDemanda { get; set; }

        public List<TrilhaRecomendadaDto> Trilhas { get; set; } = new();
    }
}
