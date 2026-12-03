namespace API.DTOs.MetricaDto;

public sealed class ListarHistoricoMetricaDto
{
    public long Log_MetricaId { get; init; }
    public Guid UsuarioId { get; init; }
    public DateTime PeriodoInicio { get; init; }
    public DateTime PeriodoFim { get; init; }
    public DateTime DataFechamento { get; init; }
    public decimal NotaQuantidade { get; init; }
    public decimal NotaVelocidade { get; init; }
    public decimal NotaQualidade { get; init; }

    // Só vêm preenchidos se o filtro pediu
    public MetricaVelocidadeDto? Velocidade { get; init; }
    public MetricaQuantidadeDto? Quantidade { get; init; }
    public MetricaQualidadeDto? Qualidade { get; init; }
}