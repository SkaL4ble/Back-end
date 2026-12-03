namespace API.DTOs.MetricaDto
{
    public class FiltroMetricaDto
    {
        public DateTime PeriodoInicial { get; set; }
        public DateTime PeriodoFinal { get; set; }
        public bool? IncluirVelocidade { get; set; }
        public bool? IncluirQuantidade { get; set; }
        public bool? IncluirQualidade { get; set; }
    }
}
