namespace API.DTOs.MetricaDto
{
    public class MetricaQuantidadeDto
    {
        public int TicketsAtribuidos { get; init; }
        public int TicketsConcluidos { get; init; }
        public int TicketsAltaConcluidos { get; init; }
        public int TicketsMediaConcluidos { get; init; }
        public int TicketsBaixaConcluidos { get; init; }
        public decimal PontosQuantidade { get; init; }
    }
}
