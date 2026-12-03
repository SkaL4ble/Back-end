namespace API.DTOs.MetricaDto
{
    public class MetricaVelocidadeDto
    {
        public int TicketsComPrazo { get; init; }
        public int TicketsConcluidosNoPrazo { get; init; }
        public int TicketsConcluidosAtrasados { get; init; }
        public int TicketsAbertosAtrasados { get; init; }
        public int DiasAtrasoAcumulados { get; init; }
        public int DiasSemAtividade { get; init; }
    }
}
