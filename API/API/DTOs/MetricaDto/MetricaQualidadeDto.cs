namespace API.DTOs.MetricaDto
{
    public class MetricaQualidadeDto
    {
        public decimal QualidadeSonar { get; init; }
        public decimal? QualidadeManutencao { get; init; }
        public decimal? QualidadeConfiabilidade { get; init; }
        public decimal? QualidadeSeguranca { get; init; }
        public int IssuesManutencao { get; init; }
        public int IssuesConfiabilidade { get; init; }
        public int IssuesSeguranca { get; init; }
        public DateTime? DataUltimaQualidadeSonar { get; init; }
    }
}
