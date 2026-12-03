using API.Domains;
using API.DTOs.MetricaDto;

namespace API.DTOs.ListarMetricaDto
{
    public class ListarMetricaDto
    {
        public Guid UsuarioId { get; init; }
        public DateTime PeriodoInicio { get; init; }
        public DateTime PeriodoFim { get; init; }
        public decimal NotaQuantidade { get; init; }
        public decimal NotaVelocidade { get; init; }
        public decimal NotaQualidade { get; init; }
        public DateTime DataAtualizacao { get; init; }
        public DateTime? UltimaAtividade { get; init; }

        // Só vêm preenchidos se o filtro pediu
        public MetricaVelocidadeDto? Velocidade { get; init; }
        public MetricaQuantidadeDto? Quantidade { get; init; }
        public MetricaQualidadeDto? Qualidade { get; init; }
    }
}
